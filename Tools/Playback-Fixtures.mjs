import assert from 'node:assert/strict';
import { spawn, spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { setTimeout as delay } from 'node:timers/promises';
import { readFile, mkdir, stat } from 'node:fs/promises';
import { createServer } from 'node:http';
import { fileURLToPath } from 'node:url';

const dir = fileURLToPath(new URL('../.utmp/playback-fixtures/', import.meta.url));
const path = name => dir + name;
const endpoints = {
    '.mp4': 'video/mp4',
    '.ts': 'video/mp2t',
    '.m3u8': 'application/vnd.apple.mpegurl',
};

function ffmpeg(args) {
    const result = spawnSync('ffmpeg', ['-v', 'error', '-nostdin', ...args], {
        maxBuffer: 16 * 1024 * 1024,
    });
    if (result.error) throw result.error;
    if (result.status !== 0) throw new Error(result.stderr.toString());
    return result.stdout;
}

async function generate() {
    await mkdir(dir, { recursive: true });
    ffmpeg(['-y', '-f', 'lavfi', '-i', 'testsrc2=size=640x360:rate=24',
        '-f', 'lavfi', '-i', 'aevalsrc=0.25*sin(2*PI*440*t)*lt(mod(t\\,6)\\,2)|0.25*sin(2*PI*660*t)*gte(mod(t\\,6)\\,2)*lt(mod(t\\,6)\\,4):s=48000',
        '-t', '24', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-g', '48', '-sc_threshold', '0',
        '-c:a', 'aac', '-movflags', '+faststart', path('channels.mp4')]);
    ffmpeg(['-y', '-i', path('channels.mp4'), '-c', 'copy', '-f', 'hls', '-hls_time', '2',
        '-hls_list_size', '0', '-hls_playlist_type', 'vod',
        '-hls_segment_filename', path('segment%02d.ts'), path('stream.m3u8')]);
}

function fixtureServer() {
    const buffer = { released: false, pending: new Set() };
    const stall = { released: false, pending: new Set() };
    async function send(req, res, name) {
        if (res.destroyed) return;
        const contents = await readFile(path(name));
        const range = req.headers.range;
        res.setHeader('Content-Type', endpoints[name.slice(name.lastIndexOf('.'))]);
        res.setHeader('Cache-Control', 'no-store');
        res.setHeader('Accept-Ranges', 'bytes');
        let first = 0;
        let last = contents.length - 1;
        if (range) {
            const match = /^bytes=(\d+)-(\d*)$/.exec(range);
            if (match) {
                first = Number(match[1]);
                if (match[2]) last = Math.min(last, Number(match[2]));
            }
            if (!match || first > last) {
                res.writeHead(416, { 'Content-Range': 'bytes */' + contents.length }).end();
                return;
            }
            res.statusCode = 206;
            res.setHeader('Content-Range', 'bytes ' + first + '-' + last + '/' + contents.length);
        }
        res.setHeader('Content-Length', last - first + 1);
        res.end(req.method === 'HEAD' ? undefined : contents.subarray(first, last + 1));
    }

    // A decoder can leave its second HLS connection idle while a segment is held.
    return createServer({ keepAliveTimeout: 30000 }, async (req, res) => {
        const url = req.url;
        try {
            if (req.method === 'POST' && url === '/buffer/reset') {
                if (buffer.pending.size) { res.writeHead(409).end(); return; }
                buffer.released = false;
                res.writeHead(204).end();
                return;
            }
            if (req.method === 'POST' && url === '/buffer/release') {
                if (!buffer.pending.size) { res.writeHead(409).end(); return; }
                buffer.released = true;
                for (const release of buffer.pending) release();
                buffer.pending.clear();
                res.writeHead(204).end();
                return;
            }
            if (req.method !== 'GET' && req.method !== 'HEAD') {
                res.writeHead(405).end();
                return;
            }
            if (url === '/timeout.mp4') {
                console.log('[fixture] Holding first-frame response');
                return;
            }
            if (url === '/channels.mp4') return await send(req, res, 'channels.mp4');
            const match = /^\/(buffer|stall)\/(stream\.m3u8|segment(\d{2})\.ts)$/.exec(url);
            if (!match) { res.writeHead(404).end(); return; }
            const [, route, name, index] = match;
            const gate = route === 'buffer' ? buffer : stall;
            if (!gate.released && Number(index) >= 4) {
                console.log('[fixture] Holding ' + route + '/' + name);
                await new Promise(resolve => {
                    const closed = () => { gate.pending.delete(release); resolve(); };
                    const release = () => { res.off('close', closed); resolve(); };
                    gate.pending.add(release);
                    res.once('close', closed);
                });
            }
            await send(req, res, name);
        } catch (err) {
            if (!res.headersSent) res.writeHead(err.code === 'ENOENT' ? 404 : 500);
            res.end();
        }
    });
}

function checkStereo() {
    const pcm = ffmpeg(['-i', path('channels.mp4'), '-map', '0:a:0', '-f', 'f32le', '-']);
    const rms = (channel, second) => {
        let sum = 0;
        for (let i = second * 48000; i < (second + 0.5) * 48000; i++) {
            const sample = pcm.readFloatLE(8 * i + 4 * channel);
            sum += sample * sample;
        }
        return Math.sqrt(sum / 24000);
    };
    for (const [second, active] of [[1, 0], [3, 1], [5, -1]]) {
        for (let ch = 0; ch < 2; ch++) assert(ch === active ? rms(ch, second) > 0.1 : rms(ch, second) < 0.001);
    }
    console.log('PASS decoded fixture left-only, right-only and silence');
}

async function listen(server, port) {
    await new Promise((resolve, reject) => {
        server.once('error', reject);
        server.listen(port, '127.0.0.1', resolve);
    });
    return 'http://127.0.0.1:' + server.address().port;
}

// Decode over HTTP while this process services the requests. One grey byte per frame
// gives us a progress counter without storing frames or relying on FFmpeg log syntax.
async function checkStream(origin, route) {
    const process = spawn('ffmpeg', ['-v', 'error', '-nostdin',
        '-i', origin + '/' + route + '/stream.m3u8', '-map', '0:v', '-vf', 'scale=1:1',
        '-pix_fmt', 'gray', '-f', 'rawvideo', '-'], { stdio: ['ignore', 'pipe', 'inherit'] });
    const closed = once(process, 'close');
    let frames = 0;
    process.stdout.on('data', data => { frames += data.length; });
    try {
        const deadline = Date.now() + 15000;
        while (frames < 120 && process.exitCode === null && Date.now() < deadline) await delay(100);
        await delay(1000);
        const frozen = frames;
        assert(frozen >= 120 && frozen <= 192, route + ' should block within the first eight seconds');
        await delay(5500);
        assert.equal(process.exitCode, null, route + ' decoder exited during the hold');
        assert.equal(frames, frozen, route + ' decoder advanced during the hold');
        if (route === 'buffer') {
            const response = await fetch(origin + '/buffer/release', { method: 'POST' });
            assert.equal(response.status, 204);
            const end = Date.now() + 15000;
            while (process.exitCode === null && Date.now() < end) await delay(100);
            assert.equal(process.exitCode, 0, 'decoder did not finish after release');
            await closed;
            assert.equal(frames, 24 * 24);
        }
        console.log('PASS FFmpeg HTTP', route, 'held at', frozen, 'frames, finished check at', frames);
    } finally {
        if (process.exitCode === null) process.kill();
        await closed;
    }
}

async function checkHttp() {
    const server = fixtureServer();
    const origin = await listen(server, 0);
    try {
        const range = await fetch(origin + '/channels.mp4', { headers: { Range: 'bytes=0-63' } });
        assert.equal(range.status, 206);
        assert.equal((await range.arrayBuffer()).byteLength, 64);
        for (const route of ['/timeout.mp4', '/buffer/segment04.ts', '/stall/segment04.ts']) {
            await assert.rejects(fetch(origin + route, { signal: AbortSignal.timeout(350) }), { name: 'TimeoutError' });
        }
        const playlist = await (await fetch(origin + '/buffer/stream.m3u8')).text();
        assert.match(playlist, /segment04\.ts/);
        assert.match(playlist, /#EXT-X-ENDLIST/);
        const segment = await fetch(origin + '/buffer/segment03.ts');
        assert.equal(segment.status, 200);
        await segment.arrayBuffer();
        const post = async action => (await fetch(origin + '/buffer/' + action, { method: 'POST' })).status;
        assert.equal(await post('release'), 409, 'release requires a pending segment');
        await checkStream(origin, 'buffer');
        await checkStream(origin, 'stall');
        assert.equal(await post('reset'), 204);
        await assert.rejects(fetch(origin + '/buffer/segment04.ts', { signal: AbortSignal.timeout(350) }), { name: 'TimeoutError' });
        assert.equal((await fetch(origin + '/stall/release', { method: 'POST' })).status, 405);
        console.log('PASS MP4 ranges, startup hold, HLS gate, release and independent stall');
    } finally {
        server.closeAllConnections();
        server.close();
    }
}

if (process.argv.includes('--check')) {
    await generate();
    checkStereo();
    ffmpeg(['-i', path('stream.m3u8'), '-f', 'null', '-']);
    console.log('PASS HLS fixture decodes from disk');
    await checkHttp();
} else {
    await Promise.all(['channels.mp4', 'stream.m3u8'].map(name => stat(path(name)))).catch(() => generate());
    const port = Number(process.argv[2] ?? 48848);
    console.log('DVR fixtures at ' + await listen(fixtureServer(), port));
}
