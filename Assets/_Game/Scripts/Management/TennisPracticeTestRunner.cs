#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FastFoodPrototype.Editor
{
    public sealed class TennisPracticeTestRunner : MonoBehaviour
    {
        public string Status = "Starting";
        public readonly List<string> Checks = new List<string>();
        Keyboard keyboard;
        Mouse mouse;
        TennisPractice practice;
        Vector3 returnPosition, cameraLocal;
        Transform cameraParent;

        IEnumerator Start()
        {
            yield return null;
            practice = FindFirstObjectByType<TennisPractice>();
            Check(practice && practice.avatar && practice.avatar.motions, "Practice and nine motion assets exist");
            if (!practice) { Finish(); yield break; }
            keyboard = InputSystem.AddDevice<Keyboard>("TennisTestKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("TennisTestMouse");
            var player = practice.player; var character = player.GetComponent<CharacterController>();
            character.enabled = false; player.transform.SetPositionAndRotation(new Vector3(22.8f, .15f, 26.35f), Quaternion.LookRotation(Vector3.right)); character.enabled = true;
            player.cameraTransform.localRotation = Quaternion.identity;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            yield return null;
            returnPosition = player.transform.position; cameraLocal = player.cameraTransform.localPosition; cameraParent = player.cameraTransform.parent;
            var interaction = player.GetComponent<PlayerInteraction>(); interaction.RefreshTarget();
            Check(interaction.Target is TennisGate, "Gate is reachable by the existing E interaction ray");
            yield return KeyDown(Key.E); yield return ReleaseKeys();
            Check(practice.IsActive, "Actual E key enters tennis practice");
            if (!practice.IsActive) { Finish(); yield break; }
            Check(!player.enabled && !interaction.enabled && !player.CanControl, "City inputs are suspended during tennis");
            Check(practice.avatar.racketSocket && practice.avatar.racketSocket.parent.name == "hand_r", "Racket socket is attached to the right hand");
            Check(Vector3.Dot(player.cameraTransform.forward, practice.Forward) > .7f && Vector3.Dot(player.cameraTransform.position - player.transform.position, practice.Forward) < -1,
                "Camera is behind the character looking towards the net");
            Vector3 from = player.transform.position;
            yield return KeyDown(Key.W); yield return new WaitForSeconds(.35f); yield return ReleaseKeys();
            float walking = Vector3.Dot(player.transform.position - from, practice.Forward);
            Check(walking > .6f && practice.avatar.CurrentMotion, "W moves forward with locomotion animation");
            from = player.transform.position;
            yield return KeyDown(Key.W, Key.LeftShift); yield return new WaitForSeconds(.35f); yield return ReleaseKeys();
            float running = Vector3.Dot(player.transform.position - from, practice.Forward);
            Check(running > walking * 1.35f, "Holding Shift runs faster than walking");
            from = player.transform.position;
            yield return KeyDown(Key.S); yield return new WaitForSeconds(.2f); yield return ReleaseKeys();
            Check(Vector3.Dot(player.transform.position - from, practice.Forward) < -.3f, "S moves backwards while facing the net");
            from = player.transform.position;
            yield return KeyDown(Key.A); yield return new WaitForSeconds(.2f); yield return ReleaseKeys();
            Check(Vector3.Dot(player.transform.position - from, practice.Right) < -.3f, "A shuffles left");
            from = player.transform.position;
            yield return KeyDown(Key.D); yield return new WaitForSeconds(.2f); yield return ReleaseKeys();
            Check(Vector3.Dot(player.transform.position - from, practice.Right) > .3f, "D shuffles right");
            int contacts = practice.avatar.ContactCount;
            yield return Click(1);
            Check(practice.avatar.IsSwinging && practice.avatar.LastShot == TennisShot.Forehand, "Actual left mouse click starts a right-handed forehand");
            Check(!practice.TrySwing(TennisShot.Backhand), "A stroke cannot be interrupted by repeated clicks");
            yield return new WaitForSeconds(1.3f);
            Check(!practice.avatar.IsSwinging && practice.avatar.ContactCount == contacts + 1, "Forehand has one contact event and returns to ready");
            contacts = practice.avatar.ContactCount;
            yield return Click(2);
            Check(practice.avatar.IsSwinging && practice.avatar.LastShot == TennisShot.Backhand, "Actual right mouse click starts backhand with the same racket hand");
            yield return new WaitForSeconds(1.4f);
            Check(!practice.avatar.IsSwinging && practice.avatar.ContactCount == contacts + 1, "Backhand completes once and returns to ready");
            practice.avatar.motions.forehand.SampleAnimation(practice.avatar.animator.gameObject, practice.avatar.motions.forehand.length * .53f);
            float forehandSide = Vector3.Dot(practice.avatar.racketSocket.position - player.transform.position, practice.Right);
            practice.avatar.motions.backhand.SampleAnimation(practice.avatar.animator.gameObject, practice.avatar.motions.backhand.length * .53f);
            float backhandSide = Vector3.Dot(practice.avatar.racketSocket.position - player.transform.position, practice.Right);
            Check(forehandSide > .1f && backhandSide < -.04f, "Right racket hand reaches the correct side of the body for each stroke");
            practice.avatar.motions.ready.SampleAnimation(practice.avatar.animator.gameObject, 0);
            from = player.transform.position; float began = Time.time;
            yield return KeyDown(Key.W, Key.D); yield return new WaitForSeconds(.2f); yield return ReleaseKeys();
            var diagonal = player.transform.position - from; diagonal.y = 0;
            Check(diagonal.magnitude <= practice.walkSpeed * (Time.time - began) + .08f, "Actual diagonal input does not move faster than walking");
            from = player.transform.position; contacts = practice.avatar.ContactCount;
            yield return KeyDown(Key.W); yield return Click(1); yield return new WaitForSeconds(.2f); yield return ReleaseKeys();
            Check(practice.avatar.IsSwinging && Vector3.Dot(player.transform.position - from, practice.Forward) > .35f,
                "Character can keep moving while playing a forehand");
            yield return new WaitForSeconds(1.1f);
            Check(!practice.avatar.IsSwinging && practice.avatar.ContactCount == contacts + 1, "Moving stroke produces one contact and recovers");
            yield return KeyDown(Key.A, Key.LeftShift); yield return new WaitForSeconds(1.4f); yield return ReleaseKeys();
            Check(Mathf.Abs(Vector3.Dot(player.transform.position - practice.courtCenter, practice.Right)) <= practice.lateralLimit + .05f, "Player remains inside the court practice boundary");
            Status = "Preview";
            Time.timeScale = 0;
            yield return new WaitUntil(() => Time.timeScale > 0);
            yield return KeyDown(Key.Escape); yield return ReleaseKeys(); yield return null;
            Check(!practice.IsActive && player.enabled && interaction.enabled && player.CanControl, "Escape exits and restores city controls");
            Check(Vector3.Distance(player.transform.position, returnPosition) < .08f, "Player returns to their position outside the gate");
            Check(player.cameraTransform.parent == cameraParent && Vector3.Distance(player.cameraTransform.localPosition, cameraLocal) < .001f, "First-person camera parent and position are restored");
            Check(!practice.avatar.gameObject.activeSelf, "Tennis visual is hidden after exit");
            Finish();
        }
        IEnumerator KeyDown(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); yield return null; yield return null; }
        IEnumerator ReleaseKeys() { InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null; }
        IEnumerator Click(ushort buttons)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
        }
        void Check(bool pass, string message) { var line = (pass ? "PASS " : "FAIL ") + message; Checks.Add(line); Debug.Log("TENNIS_TEST " + line); }
        void Finish()
        {
            Status = Checks.Any(c => c.StartsWith("FAIL")) ? "FAIL" : "PASS";
            Directory.CreateDirectory("Temp/TennisPlaytest"); File.WriteAllLines("Temp/TennisPlaytest/results.txt", Checks);
            ReleaseDevices(); Debug.Log("TENNIS_TEST_RESULT " + Status);
        }
        public void Resume() { Time.timeScale = 1; Status = "Checking exit"; }
        void ReleaseDevices() { if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse); keyboard = null; mouse = null; }
        void OnDestroy() { ReleaseDevices(); Time.timeScale = 1; }
    }
}
#endif
