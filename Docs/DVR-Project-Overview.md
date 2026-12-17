# DVR | A cinema you can step into

**Project overview · 16 December 2026 · Meta Quest 3 · Unity 6000.3.19f1**

## Aim

DVR brings films and live TV into a viewer’s room. The viewer can pick up a virtual disc, watch a film on a screen they place, and switch to a dark cinema. Step Inside extends that experience for specially prepared shows. A viewer can enter the action, walk around the performers and return to the same moment in the ongoing performance.

## What works today

| Experience | What the viewer can do | Evidence |
| --- | --- | --- |
| Cinema | Load a disc or use the library, reposition the screen, select Flat or Curved, enable AI depth or hide the room in Immersive. | Earlier Quest testing is recorded in [REVIEW](../REVIEW.md). The new simulator run exercised these display modes with the bundled film. |
| Media | Play the bundled film, browse IPTV or connect personal media through the Drive companion. Official streaming services open separately. | The simulator verified local playback. Android streaming and account flows need separate checks. |
| Sound and controls | Change volume and arrange room speakers. Press B or Y to reveal controls and X to recenter the screen while keeping the deck in place. | The cinema has these controls. Speaker clarity and physical reach still need a wearer review. |
| Step Inside | Choose **Afterglow** in Library, select **Step inside**, walk around two dancing performers, then press **B** or **Y** and select **Return to cinema**. | The simulator exercised entry, the changing viewpoint, return and another cycle with one performance camera and three audio sources. |

## How it works

Unity generates the cinema from project code. The Meta Interaction SDK connects tracked controllers to discs and buttons. Unity VideoPlayer decodes the local film. On Android, Media3 and a native texture bridge deliver streamed pictures to the same screen. AI depth estimates surface relief for a picture. A single picture contains no reliable view of what is hidden behind it.

**Afterglow** is a separate, original 3D performance. Its venue has a floor, ceiling, seating, stage lighting and scenery surrounding two articulated performers. A moving virtual camera films the choreography onto the cinema screen. During a short fade, the app hides the cinema and passthrough, stops rendering the film camera and shows the same geometry directly to the tracked viewer. The app leaves head movement under the viewer’s control.

An audio clock drives the choreography and a 16-second musical loop. Two melodies follow the performers and a third source plays the house rhythm. The same three tracks blend from the cinema mix to positional audio as the viewer enters. On return, the camera resumes filming the ongoing show and the cinema settings are reapplied.

## What the tests establish

In Unity on Windows with Meta XR Simulator, the test inserted a film through a simulated UI ray, checked advancing video frames, switched screen shape, obtained AI depth output, entered Immersive and ejected the film. The Afterglow test checked a moving preview, entry by ray, hidden cinema, playing spatial sources, a scripted 360-degree orbit, continuous time on return and repeated entry without duplicate scene objects. The orbit is confined to the Editor test. The automated test calls the return-control handler directly.

**Still open** — physical Quest frame time, stereo comfort, controller ergonomics, perceived sound direction and the new Android build. A simulator check cannot establish how the headset feels. The previous Quest APK predates this feature.

## Future scope

1. **Validate on Quest 3.** Inspect both eyes, horizon, floor height, hand reach, sound direction and repeated transitions. Measure frame time and memory before raising visual detail.
2. **Prepare one real shot locally.** Start with a short, continuous camera move using footage cleared for processing. Separate moving people, estimate camera motion and depth, then manually rebuild surfaces the camera never saw.
3. **Package compatible scenes.** Align geometry, animation, audio and timestamps with a source clip. Offer entry only when a matching scene is available. Keep regular playback and IPTV independent.
4. **Expand only after measuring.** Compare reconstruction quality, memory use, processing time and headset playback cost. Automatic conversion of arbitrary movies remains research.

See the [Antigravity guide](../ANTIGRAVITY.md) for project paths, test commands and engineering priorities.
