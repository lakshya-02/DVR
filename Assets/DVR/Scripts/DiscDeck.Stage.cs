using System.Collections;
using UnityEngine;

namespace DVR
{
    public sealed partial class DiscDeck
    {
        private Afterglow stage;
        private bool changingView;
        private Transform Door => scene.door.transform.parent;

        private static bool ControlsPressed() =>
            OVRInput.GetDown(OVRInput.RawButton.B | OVRInput.RawButton.Y, OVRInput.Controller.Touch);

        private void Skip(int direction)
        {
            if (stage) stage.Seek(direction * 10);
            else if (IsLive) StepChannel(direction);
            else Television.SeekRelative(direction * 10);
        }

        private void PlayPerformance()
        {
            if (stage) { ToggleDiscLibrary(); return; }
            if (loaded != null) Eject();
            Television.Stop();
            scene.screenEffects.StopTuning();
            stage = new GameObject("Afterglow").AddComponent<Afterglow>();
            stage.Prepare(scene.stageShader);
            PositionStage();
            scene.surface.Texture = stage.Film;
            scene.surface.Visible = true;
            showingLibrary = false;
            RefreshPanel();
            if (controlsVisible) ToggleControls();
            hadPicture = true;
            PositionDoor();
        }

        private void PositionStage()
        {
            var center = scene.station.position + scene.station.forward * 3.2f;
            center.y = 0;
            stage.transform.SetPositionAndRotation(center, scene.station.rotation);
            foreach (var eye in scene.head.GetComponentInParent<OVRCameraRig>().GetComponentsInChildren<Camera>(true))
            {
                if (stage.Inside) eye.cullingMask |= 1 << Afterglow.Layer;
                else eye.cullingMask &= ~(1 << Afterglow.Layer);
            }
        }

        private void PositionDoor()
        {
            Door.SetPositionAndRotation(scene.screen.TransformPoint(0,-.31f,-.05f) - Vector3.up*.078f, scene.screen.rotation);
            Door.gameObject.SetActive(!showingLibrary && !scene.settingsPanel.activeSelf && !scene.speakerPanel.activeSelf);
        }

        private void StopPerformance()
        {
            Door.gameObject.SetActive(false);
            stage.gameObject.SetActive(false);
            Destroy(stage.gameObject);
            stage = null;
            Television.Stop();
            showingLibrary = true;
            hadPicture = false;
            RefreshPanel();
            if (!controlsVisible) ToggleControls();
            else sourceMotion.Show();
        }

        private void ToggleReturn()
        {
            var forward = Vector3.ProjectOnPlane(scene.head.forward,Vector3.up);
            if (forward.sqrMagnitude < .01f) forward = scene.station.forward;
            var facing = Quaternion.LookRotation(forward);
            Door.SetPositionAndRotation(scene.head.position + facing * new Vector3(0,-.22f,1.35f),facing);
            Door.gameObject.SetActive(!Door.gameObject.activeSelf);
        }

        private void CrossDoor()
        {
            if (!stage || changingView || AnyDiscHeld()) return;
            StartCoroutine(ChangeView(!stage.Inside));
        }

        private IEnumerator ChangeView(bool enter)
        {
            changingView = true;
            Door.gameObject.SetActive(false);
            scene.fade.enabled = true;
            for (int pass = 0; pass < 2; pass++)
            {
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .32f)
                {
                    var f = Mathf.SmoothStep(0,1,t);
                    scene.fade.color = new Color(0,0,0,pass == 0 ? f : 1-f);
                    var mix = (pass+f)*.5f;
                    stage.InteriorMix = enter ? mix : 1-mix;
                    yield return null;
                }
                if (pass != 0) continue;
                scene.fade.color = Color.black;
                yield return null;
                stage.Inside = enter;
                PositionStage();
                scene.passthrough.enabled = !enter && !theaterMode;
                scene.station.gameObject.SetActive(!enter);
                Label(scene.door).text = enter ? "Return to cinema" : "Step inside";
                if (enter) scene.depth.SetActive(false);
                else
                {
                    scene.surface.Texture = stage.Film;
                    scene.surface.Visible = true;
                    scene.depth.SetActive(stereoMode == StereoMode.AiDepth);
                    PositionDoor();
                }
                yield return null;
            }
            stage.InteriorMix = enter ? 1 : 0;
            scene.fade.enabled = false;
            changingView = false;
        }
    }
}
