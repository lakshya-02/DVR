using System;
using System.Collections.Generic;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace DVR
{
    public sealed partial class DiscDeck : MonoBehaviour
    {
        [Serializable]
        public sealed class DiscObject
        {
            public string catalogId;
            public Transform home;
            public Rigidbody body;
            public Grabbable grabbable;
            public GameObject[] interactions;

            internal readonly HashSet<int> pointers = new();
            internal Action<PointerEvent> listener;
            internal ChannelCatalog.Disc media;
            internal bool released;
            internal XRNode hand;
        }

        [Serializable]
        public sealed class SceneLinks
        {
            public Transform head, leftController, rightController, station, slot, screen, shelf;
            public GameObject sourcePanel, driveIdentity, speakerPanel, settingsPanel;
            public DiscObject[] discs;
            public Button[] rows, discButtons;
            public Button previous, next, search, back, random, eject, panelEject;
            public Button room, recenter, move, settings, hide, reveal, floatingReveal, netflix, prime, discLibrary, driveLibrary;
            public Button youtube, hotstar, category, externalPlayer, sound, curve, stereo;
            public Button pause, rewind, forward, quieter, louder;
            public Button performance, door;
            public Image fade;
            public Shader stageShader;
            public Button speakerLayout, addSpeakers, removeSpeakers, resetSpeakers;
            public TMP_Text title, status, footer, screenStatus, volumeLabel, driveAccount, servicesCaption;
            public RawImage qr;
            public Image readyLight;
            public Television television;
            public ScreenEffects screenEffects;
            public OVRPassthroughLayer passthrough;
            public SpeakerRig speakers;
            public ScreenSurface surface;
            public DepthEstimator depth;
            public PersonalDrivePanel personal;
            public AudioSource mechanicalAudio;
        }

        [SerializeField] private SceneLinks scene;

        private readonly System.Random random = new();
        private DiscObject loaded;
        private int page;
        private int selected = -1;
        private float volume = 1;
        private bool placed;
        private bool theaterMode;
        private bool controlsVisible = true;
        private enum Adjustment { None, Screen }
        private Adjustment adjustment;
        private bool showingLibrary = true;
        private bool hadPicture;
        private Vector2 screenOffset;
        private uint handoffRequest;

        // Live discs: curated channels first, then the disc's iptv-org playlist once it loads.
        private readonly Dictionary<string, List<ChannelCatalog.Channel>> lineups = new();
        private readonly HashSet<string> fetched = new(), playlistFailed = new();
        private readonly HashSet<string> playlistLoaded = new(), unavailableChannels = new();
        private readonly HashSet<string> fetching = new();
        private string channelSearch = "";
        private TouchScreenKeyboard channelKeyboard;
        private readonly List<int> view = new();
        private string category;
        private bool loadPlaylists = true;
        private int surfDirection, surfFailures;
        private uint tuneRequest;
        private float screenScale = 1;
        private Vector3 screenPosition;
        private PanelMotion controlsMotion, sourceMotion, restoreMotion;

        private Television Television => scene.television;
        private List<ChannelCatalog.Channel> Lineup => loaded == null ? new List<ChannelCatalog.Channel>() : LineupFor(loaded);
        private bool IsPersonal => loaded?.media.Kind == ChannelCatalog.DiscKind.Personal;
        private bool IsFilm => loaded?.media.Kind is ChannelCatalog.DiscKind.OfflineFilm or ChannelCatalog.DiscKind.OnlineFilm;
        private bool IsLive => loaded != null && !IsFilm && !IsPersonal;

        public void Configure(SceneLinks links) => scene = links;

        private void Start()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var disc in scene.discs)
            {
                foreach (var media in ChannelCatalog.Discs)
                {
                    if (media.Id != disc.catalogId) continue;
                    disc.media = media;
                    break;
                }

                if (disc.media.Id == null || !ids.Add(disc.catalogId))
                    throw new InvalidOperationException($"Disc has unknown or duplicate catalog ID {disc.catalogId}.");
                disc.listener = interaction => OnDiscEvent(disc, interaction);
                disc.grabbable.WhenPointerEventRaised += disc.listener;
            }

            var rowLabels = new TMP_Text[scene.rows.Length];
            for (var i = 0; i < scene.rows.Length; i++)
            {
                var index = i;
                rowLabels[i] = Label(scene.rows[i]);
                scene.rows[i].onClick.AddListener(() => SelectRow(index));
            }

            for (var i = 0; i < scene.discButtons.Length; i++)
            {
                var index = i;
                scene.discButtons[i].onClick.AddListener(() => SelectDisc(index));
            }

            scene.personal.Initialize(Television, scene.title, scene.status, rowLabels, scene.qr, scene.driveAccount);
            scene.personal.BindNavigation(scene.previous, scene.next, scene.search, scene.back);
            scene.personal.BindLibraryButton(scene.driveLibrary);
            scene.driveLibrary.onClick.AddListener(() => scene.personal.ToggleLibrary());
            scene.discLibrary.onClick.AddListener(ToggleDiscLibrary);
            scene.previous.onClick.AddListener(() => StepPage(-1));
            scene.next.onClick.AddListener(() => StepPage(1));
            scene.search.onClick.AddListener(() =>
            {
                if (IsPersonal) scene.personal.Search();
                else if (IsLive && channelKeyboard == null && TouchScreenKeyboard.isSupported)
                    channelKeyboard = TouchScreenKeyboard.Open(channelSearch, TouchScreenKeyboardType.Default, false, false, false, false, "Channel name or category", 80);
            });
            scene.back.onClick.AddListener(() =>
            {
                if (IsPersonal) scene.personal.Back();
                else if (IsLive)
                {
                    channelSearch = ""; category = null; page = 0;
                    if (!fetching.Contains(loaded.media.Id))
                    {
                        fetched.Remove(loaded.media.Id); playlistLoaded.Remove(loaded.media.Id); playlistFailed.Remove(loaded.media.Id);
                    }
                    RebuildView(); DisplayChannelPage(); scene.status.text = LiveStatus();
                }
            });
            scene.random.onClick.AddListener(RandomChannel);
            scene.eject.onClick.AddListener(Eject);
            scene.panelEject.onClick.AddListener(Eject);
            scene.recenter.onClick.AddListener(Recenter);
            scene.room.onClick.AddListener(ToggleTheater);
            scene.move.onClick.AddListener(() => SetAdjustment(Adjustment.Screen));
            scene.settings.onClick.AddListener(() =>
            {
                var open = !scene.settingsPanel.activeSelf && !scene.speakerPanel.activeSelf;
                scene.settingsPanel.SetActive(open);
                scene.speakerPanel.SetActive(false);
                Label(scene.settings).text = open ? "Close" : "Settings";
                if (open) sourceMotion.Hide();
                else if (showingLibrary || IsLive || IsPersonal) sourceMotion.Show();
            });
            scene.hide.onClick.AddListener(ToggleControls);
            scene.reveal.onClick.AddListener(ToggleControls);
            scene.floatingReveal.onClick.AddListener(ToggleControls);
            scene.netflix.onClick.AddListener(() => OpenService("Netflix", "https://www.netflix.com/"));
            scene.prime.onClick.AddListener(() => OpenService("Prime Video", "https://www.primevideo.com/"));
            scene.youtube.onClick.AddListener(() => OpenService("YouTube", "https://www.youtube.com/"));
            scene.hotstar.onClick.AddListener(() => OpenService("JioHotstar", "https://www.hotstar.com/in"));
            scene.externalPlayer.onClick.AddListener(OpenInPlayer);
            scene.category.onClick.AddListener(CycleCategory);
            Label(scene.sound).text = "Speakers";
            scene.sound.onClick.AddListener(() => { scene.settingsPanel.SetActive(false); scene.speakerPanel.SetActive(true); });
            Label(scene.speakerLayout).text = scene.speakers.Label;
            scene.speakerLayout.onClick.AddListener(() =>
            {
                scene.speakers.Cycle();
                Label(scene.speakerLayout).text = scene.speakers.Label;
                scene.footer.text = scene.speakers.Current == SpeakerRig.Layout.Headphones
                    ? "Sound plays directly in the headset."
                    : "Point at a speaker and grab to move it.";
            });
            scene.addSpeakers.onClick.AddListener(() => { scene.speakers.AddPair(); RefreshSpeakers(); });
            scene.removeSpeakers.onClick.AddListener(() => { scene.speakers.RemovePair(); RefreshSpeakers(); });
            scene.resetSpeakers.onClick.AddListener(scene.speakers.ResetPositions);
            RefreshSpeakers();
            scene.performance.onClick.AddListener(PlayPerformance);
            scene.door.onClick.AddListener(CrossDoor);
            scene.pause.onClick.AddListener(() => { if (stage) stage.TogglePause(); else Television.TogglePause(); });
            scene.rewind.onClick.AddListener(() => Skip(-1));
            scene.forward.onClick.AddListener(() => Skip(1));
            var fonts = new HashSet<TMP_FontAsset>();
            foreach (var text in scene.station.GetComponentsInChildren<TMP_Text>(true)) fonts.Add(text.font);
            SystemFontFallback.Apply(fonts);
            scene.curve.onClick.AddListener(() => Label(scene.curve).text = scene.surface.CycleCurve().ToString());
            Label(scene.curve).text = scene.surface.Shape.ToString();
            scene.stereo.onClick.AddListener(() => ApplyStereo(stereoMode == StereoMode.Off ? StereoMode.AiDepth : StereoMode.Off));
            ApplyStereo(PlayerPrefs.GetInt("dvr.screen.stereo", 0) == 1 ? StereoMode.AiDepth : StereoMode.Off, quiet: true);
            controlsMotion = Motion(scene.settings.transform.parent.gameObject);
            sourceMotion = Motion(scene.sourcePanel);
            restoreMotion = Motion(scene.floatingReveal.transform.parent.gameObject);
            foreach (var button in scene.station.GetComponentsInChildren<Button>(true))
                if (!button.GetComponent<HoverScale>()) button.gameObject.AddComponent<HoverScale>();
            scene.quieter.onClick.AddListener(() => AdjustVolume(-0.1f));
            scene.louder.onClick.AddListener(() => AdjustVolume(0.1f));
            SetPlaybackControls();
            RefreshPanel();
            OVRManager.InputFocusLost += ReleaseHeldDiscs;
            scene.station.gameObject.SetActive(false);
#if DEVELOPMENT_BUILD && UNITY_ANDROID && !UNITY_EDITOR
            RunRequestedDeviceProbe();
#endif
        }

        private void Update()
        {
            if (!placed) return;
            if (changingView) return;
            if (stage && stage.Inside)
            {
                if (ControlsPressed()) ToggleReturn();
                return;
            }
            if (channelKeyboard != null && channelKeyboard.status != TouchScreenKeyboard.Status.Visible)
            {
                if (IsLive && channelKeyboard.status == TouchScreenKeyboard.Status.Done)
                {
                    channelSearch = channelKeyboard.text.Trim(); page = 0;
                    RebuildView(); DisplayChannelPage(); scene.status.text = LiveStatus();
                }
                channelKeyboard = null;
            }
            if (ControlsPressed())
                ToggleControls();
            if (OVRInput.GetDown(OVRInput.RawButton.X, OVRInput.Controller.LTouch) && HeadReady())
                Recenter();
            if (adjustment != Adjustment.None && !scene.settingsPanel.activeInHierarchy) SetAdjustment(Adjustment.None);
            if (adjustment != Adjustment.None)
            {
                var left = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
                AdjustPose(left);
            }
            if (stereoMode == StereoMode.AiDepth)
                Label(scene.stereo).text = !scene.depth.Active ? "3D n/a" : scene.depth.OutputValid ? "3D AI" : "3D warming";

            // Ease the screen pose while keeping its controls a constant physical size.
            var ease = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7f);
            var current = scene.screen.localScale.x;
            if (!Mathf.Approximately(current, screenScale))
            {
                var next = Mathf.Abs(current - screenScale) < 0.002f ? screenScale : Mathf.Lerp(current, screenScale, ease);
                // Uniform scale keeps the curve's shape and the depth relief true at every size.
                scene.screen.localScale = new Vector3(next, next, next);
            }

            scene.screen.localPosition = Vector3.Lerp(scene.screen.localPosition, screenPosition, ease);
            var controlScale = Vector3.one * (0.0015f / Mathf.Max(0.01f, scene.screen.lossyScale.x));
            scene.settings.transform.parent.localScale = controlScale;
            scene.floatingReveal.transform.parent.localScale = controlScale;

            if (stage) PositionDoor();
            var playing = stage || Television.HasPicture;
            if (playing != hadPicture && controlsVisible == playing) ToggleControls();
            hadPicture = playing;
            var showMessage = !playing && controlsVisible;
            if (scene.screenStatus.enabled != showMessage) scene.screenStatus.enabled = showMessage;
            scene.readyLight.color = loaded == null
                ? new Color32(217, 149, 80, 255)
                : playing ? new Color32(150, 225, 181, 255)
                : new Color(0.95f, 0.65f, 0.32f, 0.45f + 0.5f * Mathf.PingPong(Time.unscaledTime * 1.8f, 1));
            SetPlaybackControls();
        }

        private void RefreshSpeakers()
        {
            Label(scene.speakerLayout).text = scene.speakers.Label;
            scene.addSpeakers.interactable = scene.speakers.ExtraCount < 6;
            scene.removeSpeakers.interactable = scene.speakers.ExtraCount > 0;
        }

        private void LateUpdate()
        {
            if (!placed && HeadReady()) Recenter();
            if (changingView || (stage && stage.Inside)) return;

            foreach (var disc in scene.discs)
            {
                if (!disc.released) continue;
                disc.released = false;
                if (disc.pointers.Count != 0 || loaded == disc) continue;

                // The grab transform is current even before the next physics step.
                var offset = scene.slot.InverseTransformPoint(disc.body.transform.position);
                var onTray = Mathf.Abs(offset.x) <= 0.10f && Mathf.Abs(offset.y) <= 0.065f
                    && Mathf.Abs(offset.z) <= 0.095f;
                if (onTray && loaded == null) Insert(disc);
                else
                {
                    Park(disc, disc.home);
                    if (onTray) scene.footer.text = "Eject the loaded disc first.";
                }
            }
        }

        private bool HeadReady()
        {
#if UNITY_EDITOR
            if (!XRSettings.isDeviceActive) return true;
#endif
            return OVRManager.hasInputFocus && (OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.EyeCenter)
                || scene.head.localPosition.sqrMagnitude > 0.1f);
        }

        private void OnDiscEvent(DiscObject disc, PointerEvent interaction)
        {
            switch (interaction.Type)
            {
                case PointerEventType.Select:
                    disc.pointers.Add(interaction.Identifier);
                    disc.released = false;
                    var point = interaction.Pose.position;
                    var left = (point - scene.leftController.position).sqrMagnitude;
                    var right = (point - scene.rightController.position).sqrMagnitude;
                    disc.hand = left < right ? XRNode.LeftHand : XRNode.RightHand;
                    break;
                case PointerEventType.Unselect:
                    disc.released |= disc.pointers.Remove(interaction.Identifier);
                    break;
                case PointerEventType.Cancel:
                    if (disc.pointers.Remove(interaction.Identifier) && disc.pointers.Count == 0 && loaded != disc)
                        Park(disc, disc.home);
                    disc.released = false;
                    break;
            }
        }

        private void ReleaseHeldDiscs()
        {
            foreach (var disc in scene.discs)
            {
                if (disc.pointers.Count == 0 && !disc.released) continue;
                var pose = new Pose(disc.body.transform.position, disc.body.transform.rotation);
                foreach (var pointer in new List<int>(disc.pointers))
                    disc.grabbable.ProcessPointerEvent(new PointerEvent(pointer, PointerEventType.Cancel, pose));
                disc.pointers.Clear();
                disc.released = false;
                if (loaded != disc) Park(disc, disc.home);
            }
        }

        public void Recenter()
        {
            if (AnyDiscHeld()) return;

            var forward = Vector3.ProjectOnPlane(scene.head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.Cross(scene.head.right, Vector3.up);

            var deck = new Pose(scene.shelf.position, scene.shelf.rotation);
            var alreadyPlaced = placed;
            scene.station.SetPositionAndRotation(scene.head.position, Quaternion.LookRotation(forward, Vector3.up));
            if (alreadyPlaced) scene.shelf.SetPositionAndRotation(deck.position, deck.rotation);
            else
            {
                var position = scene.shelf.position;
                position.y = 0.75f;
                scene.shelf.position = position;
            }
            foreach (var disc in scene.discs)
                Park(disc, loaded == disc ? scene.slot : disc.home);
            screenOffset.x = 0;
            PositionScreen();
            if (!alreadyPlaced)
            {
                scene.screen.localPosition = screenPosition;
                scene.screen.localScale = Vector3.one * screenScale;
            }
            placed = true;
            scene.station.gameObject.SetActive(true);
            Debug.Log("[DVR] Station placed");
        }

        private void PositionScreen()
        {
            var center = theaterMode ? new Vector3(0, 0.10f, 2.6f) : new Vector3(0, 0.28f, 1.9f);
            screenScale = (theaterMode ? 4f : 2f) / 1.04f;
            screenPosition = center + new Vector3(screenOffset.x, screenOffset.y, 0);
        }

        private void ToggleTheater()
        {
            theaterMode = !theaterMode;
            Label(scene.room).text = theaterMode ? "Room view" : "Immersive";
            if (scene.passthrough != null)
            {
                scene.passthrough.textureOpacity = theaterMode ? 0 : 1;
                scene.passthrough.enabled = !theaterMode;
            }
            foreach (var renderer in scene.shelf.GetComponentsInChildren<Renderer>(true)) renderer.enabled = !theaterMode;
            foreach (var canvas in scene.shelf.GetComponentsInChildren<Canvas>(true)) canvas.enabled = !theaterMode;
            foreach (var disc in scene.discs)
                foreach (var renderer in disc.body.GetComponentsInChildren<Renderer>(true)) renderer.enabled = !theaterMode;
            scene.speakers.SetModelsVisible(!theaterMode);
            PositionScreen();
            Debug.Log($"[DVR] {(theaterMode ? "Immersive theater" : "Room view")}");
        }

        private void AdjustPose(Vector2 stick)
        {
            if (stick.sqrMagnitude < 0.04f) return;
            var movement = stick * (Time.unscaledDeltaTime * 0.32f);
            if (adjustment == Adjustment.Screen)
            {
                screenOffset += movement;
                screenOffset.x = Mathf.Clamp(screenOffset.x, -0.52f, 0.52f);
                screenOffset.y = Mathf.Clamp(screenOffset.y, -0.12f, 0.20f);
                PositionScreen();
            }
        }

        private bool AnyDiscHeld()
        {
            foreach (var disc in scene.discs)
                if (disc.pointers.Count > 0) return true;
            return false;
        }

        private void SetAdjustment(Adjustment target)
        {
            adjustment = adjustment == target ? Adjustment.None : target;
            Label(scene.move).text = adjustment == Adjustment.Screen ? "Done moving" : "Move screen";
            scene.footer.text = adjustment switch
            {
                Adjustment.Screen => "Left thumbstick moves the screen. Select Done moving to finish.",
                _ => FooterText()
            };
        }

        private void ToggleControls()
        {
            SetAdjustment(Adjustment.None);
            scene.settingsPanel.SetActive(false);
            scene.speakerPanel.SetActive(false);
            Label(scene.settings).text = "Settings";
            controlsVisible = !controlsVisible;
            if (controlsVisible)
            {
                controlsMotion.Show();
                if (showingLibrary || IsLive || IsPersonal) sourceMotion.Show();
                else sourceMotion.Hide();
                restoreMotion.Hide();
            }
            else
            {
                controlsMotion.Hide();
                sourceMotion.Hide();
                restoreMotion.Show();
                scene.screenStatus.enabled = false;
            }
        }

        private enum StereoMode { Off, AiDepth }
        private StereoMode stereoMode;

        // AI depth adds per-eye parallax to the shared picture.
        private void ApplyStereo(StereoMode mode, bool quiet = false)
        {
            stereoMode = mode;
            PlayerPrefs.SetInt("dvr.screen.stereo", (int)mode);
            scene.depth.SetActive(mode == StereoMode.AiDepth);
            Label(scene.stereo).text = mode switch
            {
                StereoMode.AiDepth => scene.depth.Active ? "3D AI" : "3D n/a",
                _ => "3D off",
            };
            if (quiet) return;
            scene.footer.text = mode switch
            {
                StereoMode.AiDepth => scene.depth.Active ? "AI depth: the picture gains real depth for each eye." : "AI depth is unavailable on this headset.",
                _ => "3D off.",
            };
        }

        private static PanelMotion Motion(GameObject panel)
        {
            if (!panel.GetComponent<CanvasGroup>()) panel.AddComponent<CanvasGroup>();
            var motion = panel.GetComponent<PanelMotion>();
            return motion ? motion : panel.AddComponent<PanelMotion>();
        }

        private void ToggleDiscLibrary()
        {
            if (loaded == null && !stage) return;
            showingLibrary = !showingLibrary;
            scene.settingsPanel.SetActive(false); scene.speakerPanel.SetActive(false);
            if (stage && !showingLibrary) sourceMotion.Hide();
            else sourceMotion.Show();
            if (showingLibrary && IsPersonal) scene.personal.Hide();
            RefreshPanel();
        }

        private void SelectDisc(int index)
        {
            if (!showingLibrary) return;
            var disc = scene.discs[index];
            if (disc.pointers.Count > 0)
            {
                scene.status.text = "Release the disc before loading it.";
                return;
            }

            if (loaded == disc)
            {
                ToggleDiscLibrary();
                return;
            }

            if (loaded != null) Eject();
            Insert(disc);
        }

        private void Insert(DiscObject disc)
        {
            if (loaded != null) return;
            if (stage) Eject();

            handoffRequest++;
            loaded = disc;
            showingLibrary = false;
            category = null;
            channelSearch = "";
            RebuildView();
            foreach (var interaction in disc.interactions) interaction.SetActive(false);
            StartCoroutine(SeatDisc(disc));
            Feedback(disc.hand);
            RefreshPanel();
            if (!controlsVisible) ToggleControls();
            if (IsFilm) PlayFilm();
            Debug.Log($"[DVR] Disc inserted {disc.media.Id}");
        }

        private System.Collections.IEnumerator SeatDisc(DiscObject disc)
        {
            var station = scene.station;
            var start = station.InverseTransformPoint(disc.body.transform.position);
            var rotation = Quaternion.Inverse(station.rotation) * disc.body.transform.rotation;
            var elapsed = 0f;
            while (loaded == disc && elapsed < 0.14f)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.SmoothStep(0, 1, elapsed / 0.14f);
                var position = Vector3.Lerp(station.TransformPoint(start), scene.slot.position, t);
                var angle = Quaternion.Slerp(station.rotation * rotation, scene.slot.rotation, t);
                disc.body.transform.SetPositionAndRotation(position, angle);
                yield return null;
            }
            if (loaded == disc) Park(disc, scene.slot);
        }

        public void Eject()
        {
            if (stage)
            {
                if (changingView || stage.Inside) return;
                StopPerformance();
                return;
            }
            if (loaded == null) return;

            var disc = loaded;
            handoffRequest++;
            if (IsPersonal) scene.personal.Hide();
            tuneRequest++;
            Television.Stop();
            scene.screenEffects.StopTuning();
            hadPicture = false;
            loaded = null;
            showingLibrary = true;
            selected = -1;
            page = 0;
            Park(disc, disc.home);
            foreach (var interaction in disc.interactions) interaction.SetActive(true);
            Feedback(disc.hand);
            RefreshPanel();
            if (!controlsVisible) ToggleControls();
            Debug.Log($"[DVR] Disc ejected {disc.media.Id}");
        }

        private void Feedback(XRNode hand)
        {
            scene.mechanicalAudio.Play();
            var device = InputDevices.GetDeviceAtXRNode(hand);
            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                device.SendHapticImpulse(0, 0.38f, 0.07f);
        }

        private static void Park(DiscObject disc, Transform target)
        {
            disc.body.transform.SetPositionAndRotation(target.position, target.rotation);
            disc.body.position = target.position;
            disc.body.rotation = target.rotation;
        }

        private void RefreshPanel()
        {
            var browse = showingLibrary;
            var personal = IsPersonal && !browse;
            var live = IsLive && !browse;
            scene.footer.text = FooterText();
            scene.performance.gameObject.SetActive(browse);
            scene.title.text = browse ? "Disc library" : stage ? "Afterglow" : loaded.media.Name;
            scene.status.text = browse ? "Choose a disc with the ray, or place it in the tray."
                : stage ? "Live 3D show" : IsFilm ? "Film" : personal ? "Google Drive" : LiveStatus();
            // The status sits under the title, below the Drive badge, or above the streaming apps.
            var statusRect = scene.status.rectTransform;
            statusRect.anchoredPosition = new Vector2(-348, browse ? 56 : personal ? 8 : 38);
            statusRect.sizeDelta = new Vector2(320, browse ? 48 : personal ? 60 : 84);
            scene.screenStatus.text = loaded == null ? "Insert a disc" : loaded.media.Name;
            Label(scene.rewind).text = live ? "CH −" : "−10s";
            Label(scene.forward).text = live ? "CH +" : "+10s";
            var hasSource = loaded != null || stage;
            Label(scene.discLibrary).text = browse && hasSource ? "Back to video" : "Library";
            scene.discLibrary.interactable = hasSource;
            scene.eject.interactable = hasSource;
            scene.panelEject.interactable = hasSource;
            scene.previous.gameObject.SetActive(live || personal);
            scene.next.gameObject.SetActive(live || personal);
            scene.search.gameObject.SetActive(personal || live);
            scene.back.gameObject.SetActive(personal || live);
            scene.search.GetComponent<RectTransform>().anchoredPosition = new Vector2(live ? -460 : 105, -94);
            scene.back.GetComponent<RectTransform>().anchoredPosition = new Vector2(live ? -348 : 218, -94);
            Label(scene.back).text = live ? "Refresh" : "Settings";
            scene.previous.interactable = true;
            scene.next.interactable = true;
            scene.random.gameObject.SetActive(live);
            scene.category.gameObject.SetActive(live);
            foreach (var service in new[] { scene.netflix, scene.prime, scene.youtube, scene.hotstar })
                service.gameObject.SetActive(browse);
            scene.servicesCaption.gameObject.SetActive(browse);
            scene.externalPlayer.gameObject.SetActive(!browse && (live || loaded?.media.Kind == ChannelCatalog.DiscKind.OnlineFilm));
            scene.driveIdentity.SetActive(personal);
            scene.driveLibrary.gameObject.SetActive(personal);
            foreach (var button in scene.discButtons) button.gameObject.SetActive(browse);
            foreach (var row in scene.rows) row.gameObject.SetActive(personal);

            if (live) DisplayChannelPage();
            if (!browse && IsFilm) SetRow(0, "Play from beginning");
            if (personal) scene.personal.Show();
        }

        private string FooterText() => stage ? "Afterglow   ·   B / Y Controls" : loaded == null ? "X Recenter   ·   B / Y Controls" : $"{loaded.media.Name}  •  Loaded";

        private List<ChannelCatalog.Channel> LineupFor(DiscObject disc)
        {
            var id = disc.media.Id;
            if (!lineups.TryGetValue(id, out var lineup))
            {
                lineup = Merge(disc, loadPlaylists ? IptvPlaylist.ReadCache(id) : null);
                lineups[id] = lineup;
            }

            var url = disc.media.PlaylistUrl;
            if (loadPlaylists && url != null && fetched.Add(id))
            {
                fetching.Add(id);
                StartCoroutine(IptvPlaylist.Fetch(id, url, text =>
                {
                    if (!this) return;
                    fetching.Remove(id);
                    if (text == null)
                    {
                        playlistFailed.Add(id);
                        if (loaded == disc && IsLive && !showingLibrary) scene.status.text = LiveStatus();
                        return;
                    }
                    var previous = LineupFor(disc);
                    var selectedUrl = loaded == disc && selected >= 0 && selected < previous.Count ? previous[selected].Url : null;
                    var refreshed = Merge(disc, text);
                    Debug.Log($"[DVR] Playlist {id}: {refreshed.Count} linked channels");
                    playlistLoaded.Add(id);
                    playlistFailed.Remove(id);
                    lineups[id] = refreshed;
                    if (loaded != disc) return;
                    selected = selectedUrl == null ? -1 : refreshed.FindIndex(channel => channel.Url == selectedUrl);
                    RebuildView();
                    if (IsLive && !showingLibrary)
                    {
                        scene.status.text = LiveStatus();
                        DisplayChannelPage();
                    }
                }));
            }
            return lineup;
        }

        private static List<ChannelCatalog.Channel> Merge(DiscObject disc, string playlist)
        {
            var lineup = new List<ChannelCatalog.Channel>(disc.media.Channels);
            if (playlist == null) return lineup;
            var curated = new HashSet<string>();
            foreach (var channel in lineup) curated.Add(channel.Url);
            lineup.AddRange(IptvPlaylist.Parse(playlist, curated));
            return lineup;
        }

        private void RebuildView()
        {
            view.Clear();
            if (loaded == null) return;
            var lineup = Lineup;
            for (var i = 0; i < lineup.Count; i++)
                if ((category == null || lineup[i].Group == category) && IptvPlaylist.Matches(lineup[i], channelSearch)) view.Add(i);
            if (view.Count == 0 && category != null)
            {
                category = null;
                RebuildView();
                return;
            }
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (view.Count - 1) / scene.rows.Length));
        }

        private string LiveStatus()
        {
            var count = Lineup.Count;
            if (count == 0) return "No channels are available.";
            var onlyCurated = loadPlaylists && loaded.media.PlaylistUrl != null && !playlistLoaded.Contains(loaded.media.Id);
            var loading = !onlyCurated ? "" : playlistFailed.Contains(loaded.media.Id)
                ? "\nThe online channel list is unavailable right now." : "\nLoading more channels…";
            return $"{view.Count} of {count} channel links. Availability varies.{loading}";
        }

        private void CycleCategory()
        {
            if (!IsLive) return;
            var counts = new Dictionary<string, int>();
            foreach (var channel in Lineup)
                if (IptvPlaylist.Matches(channel, channelSearch))
                    counts[channel.Group] = counts.TryGetValue(channel.Group, out var n) ? n + 1 : 1;
            var groups = new List<string>(counts.Keys);
            groups.Sort((a, b) => a == b ? 0 : a == "Featured" ? -1 : b == "Featured" ? 1
                : counts[a] == counts[b] ? string.CompareOrdinal(a, b) : counts[b].CompareTo(counts[a]));
            var at = category == null ? -1 : groups.IndexOf(category);
            category = at + 1 < groups.Count ? groups[at + 1] : null;
            page = 0;
            RebuildView();
            DisplayChannelPage();
        }

        private void DisplayChannelPage()
        {
            var lineup = Lineup;
            var start = page * scene.rows.Length;
            for (var i = 0; i < scene.rows.Length; i++)
            {
                var at = start + i;
                if (at < view.Count)
                {
                    var index = view[at];
                    SetRow(i, $"{(unavailableChannels.Contains(lineup[index].Url) ? "Unavailable: " : index == selected ? "▶ " : "")}{index + 1}  {lineup[index].Name}");
                }
                else
                    scene.rows[i].gameObject.SetActive(false);
            }

            scene.previous.interactable = page > 0;
            scene.next.interactable = start + scene.rows.Length < view.Count;
            scene.random.interactable = view.Count > 0;
            Label(scene.category).text = $"{category ?? "All"} · {view.Count}";
        }

        private void SetRow(int index, string value)
        {
            scene.rows[index].gameObject.SetActive(true);
            var label = Label(scene.rows[index]);
            label.text = value;
            label.color = new Color32(245, 224, 189, 255);
        }

        private void SelectRow(int index)
        {
            if (IsPersonal) scene.personal.Select(index);
            if (IsFilm && index == 0) PlayFilm();
            var at = page * scene.rows.Length + index;
            if (IsLive && at < view.Count) SelectChannel(view[at]);
        }

        private void StepPage(int direction)
        {
            if (IsPersonal)
            {
                if (direction < 0) scene.personal.Previous();
                else scene.personal.Next();
            }
            if (!IsLive) return;
            var last = Mathf.Max(0, (view.Count - 1) / scene.rows.Length);
            page = Mathf.Clamp(page + direction, 0, last);
            DisplayChannelPage();
        }

        private void SelectChannel(int index, int direction = 0)
        {
            var lineup = Lineup;
            if (!IsLive || index < 0 || index >= lineup.Count) return;
            selected = index;
            surfDirection = direction;
            if (direction == 0) surfFailures = 0;
            var at = view.IndexOf(index);
            if (at >= 0) page = at / scene.rows.Length;
            DisplayChannelPage();
            var channel = lineup[index];
            var request = ++tuneRequest;
            Debug.Log($"[DVR] Selected {channel.Name}");
            hadPicture = false;
            scene.screenEffects.Tune();
            scene.screenEffects.ShowBanner((index + 1).ToString(), channel.Name, $"{loaded.media.Name}  ·  {channel.Group}");
            Television.Play(channel.Url, message => OnChannelStatus(channel.Name, request, message),
                timeout: direction != 0 ? 10f : 0f);
        }

        private void OnChannelStatus(string name, uint request, string message)
        {
            if (request != tuneRequest) return;
            ShowPlaybackStatus(name, message);
            if (message == "Playing") { surfFailures = 0; unavailableChannels.Remove(Lineup[selected].Url); DisplayChannelPage(); return; }
            var failed = message.StartsWith("Channel unavailable", StringComparison.Ordinal)
                || message.StartsWith("Connection timed out", StringComparison.Ordinal);
            if (!failed) return;
            unavailableChannels.Add(Lineup[selected].Url);
            DisplayChannelPage();
            scene.screenEffects.StopTuning();
            // While flipping, a dead channel is skipped like a TV with no signal. Stop after a run of failures.
            if (surfDirection != 0 && ++surfFailures <= 8) StartCoroutine(SkipDeadChannel(request, surfDirection));
        }

        private System.Collections.IEnumerator SkipDeadChannel(uint request, int direction)
        {
            ShowPlaybackStatus("No signal", "Skipping to the next channel…");
            yield return new WaitForSecondsRealtime(0.8f);
            if (request == tuneRequest && IsLive) StepChannel(direction, keepFailures: true);
        }

        private void StepChannel(int direction, bool keepFailures = false)
        {
            if (!IsLive || view.Count == 0) return;
            var at = view.IndexOf(selected);
            var next = at < 0 ? (direction > 0 ? 0 : view.Count - 1) : (at + direction + view.Count) % view.Count;
            if (!keepFailures) surfFailures = 0;
            SelectChannel(view[next], direction);
        }

        public void RandomChannel()
        {
            if (!IsLive || view.Count == 0) return;
            SelectChannel(view[ChannelCatalog.PickOther(view.Count, view.IndexOf(selected), random)]);
        }

        private void OpenInPlayer()
        {
            // Public stream URLs only. Private Drive links carry a token and never leave the app.
            string url = null;
            if (IsLive && selected >= 0 && selected < Lineup.Count) url = Lineup[selected].Url;
            else if (loaded?.media.Kind == ChannelCatalog.DiscKind.OnlineFilm) url = loaded.media.Url;
            if (url == null)
            {
                scene.status.text = "Choose a channel first, then open it in another player.";
                return;
            }
            tuneRequest++;
            OpenService("Another player", url, "video/*");
        }

        private void PlayFilm()
        {
            if (!IsFilm) return;
            var film = loaded.media;
            hadPicture = false;
            tuneRequest++;
            scene.screenEffects.Tune();
            scene.screenEffects.ShowBanner("▶", film.Name, film.Kind == ChannelCatalog.DiscKind.OfflineFilm ? "On this disc" : "Streaming film");
            if (film.Kind == ChannelCatalog.DiscKind.OfflineFilm)
                Television.PlayDemo(message => ShowPlaybackStatus(film.Name, message));
            else
                Television.Play(film.Url, message => ShowPlaybackStatus(film.Name, message), movie: true);
        }

        private void ShowPlaybackStatus(string item, string message)
        {
            if (!showingLibrary) scene.status.text = $"{item}\n{message}";
            scene.screenStatus.text = $"{item}\n{message}";
        }

        private void AdjustVolume(float delta)
        {
            var previous = volume;
            volume = Mathf.Clamp01(volume + delta);
            Television.ChangeVolume(volume - previous);
            scene.volumeLabel.text = $"{Mathf.RoundToInt(volume * 100)}%";
        }

        private void SetPlaybackControls()
        {
            var movie = stage || ((IsFilm || IsPersonal) && Television.HasPicture);
            var flip = IsLive && view.Count > 0;
            scene.pause.interactable = movie;
            scene.rewind.interactable = movie || flip;
            scene.forward.interactable = movie || flip;
        }

        // A mime type turns the request into an Android chooser of installed video players.
        private void OpenService(string label, string url, string mime = null)
        {
            if (stage) Eject();
            Television.Stop();
            hadPicture = false;
            if (!controlsVisible) ToggleControls();
            ShowPlaybackStatus(label, "Opening official service…");

#if UNITY_ANDROID && !UNITY_EDITOR
            var request = ++handoffRequest;
            var unityThread = System.Threading.SynchronizationContext.Current;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    string result;
                    try
                    {
                        using var current = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                        using var app = current.GetStatic<AndroidJavaObject>("currentActivity");
                        using var uriClass = new AndroidJavaClass("android.net.Uri");
                        using var uri = uriClass.CallStatic<AndroidJavaObject>("parse", url);
                        using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW", uri);
                        if (mime == null) app.Call("startActivity", intent);
                        else
                        {
                            intent.Call<AndroidJavaObject>("setDataAndType", uri, mime)?.Dispose();
                            using var intentClass = new AndroidJavaClass("android.content.Intent");
                            using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Open with");
                            app.Call("startActivity", chooser);
                        }
                        result = "Continue in the browser or provider app. Return to DVR when finished.";
                        Debug.Log($"[DVR] {label} handoff accepted by Android");
                    }
                    catch (AndroidJavaException)
                    {
                        result = $"Could not open the service. Visit {new Uri(url).Host} in your browser.";
                        Debug.LogWarning($"[DVR] {label} handoff failed");
                    }

                    unityThread.Post(_ =>
                    {
                        if (this && request == handoffRequest) ShowPlaybackStatus(label, result);
                    }, null);
                }));
            }
            catch (AndroidJavaException)
            {
                ShowPlaybackStatus(label, $"Could not open the service. Visit {new Uri(url).Host} in your browser.");
                Debug.LogWarning($"[DVR] {label} handoff failed");
            }
#else
            Application.OpenURL(url);
            ShowPlaybackStatus(label, "Requested the official site in your browser.");
#endif
        }

        private static TMP_Text Label(Button button) => button.GetComponentInChildren<TMP_Text>(true);

        private void OnDestroy()
        {
            OVRManager.InputFocusLost -= ReleaseHeldDiscs;
            if (scene?.discs == null) return;
            foreach (var disc in scene.discs)
                if (disc.grabbable != null) disc.grabbable.WhenPointerEventRaised -= disc.listener;
        }
    }
}
