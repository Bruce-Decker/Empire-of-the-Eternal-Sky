using System.Collections;
using System.Linq;
using EternalSky.CameraSystem;
using EternalSky.Core;
using EternalSky.Simulation;
using EternalSky.UI;
using EternalSky.Units;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EternalSky.Tests
{
    /// <summary>Runs the real Battlefield scene and drives it through virtual input devices.</summary>
    public sealed class BattlefieldPlayModeTests
    {
        private BattlefieldBootstrap battlefield;
        private RtsCameraController cameraController;
        private Camera camera;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior originalBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode originalEditorBehavior;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Automated runs have no focused Game view, which would otherwise discard input.
            originalBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            originalEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            keyboard = InputSystem.AddDevice<Keyboard>("Test Keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test Mouse");

            yield return SceneManager.LoadSceneAsync("Battlefield");
            yield return null;

            battlefield = Object.FindAnyObjectByType<BattlefieldBootstrap>();
            cameraController = Object.FindAnyObjectByType<RtsCameraController>();
            camera = cameraController.GetComponent<Camera>();
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = originalBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Armies_DeployFiftySoldiersEachFacingOneAnother()
        {
            SoldierState[] soldiers = battlefield.Simulation.Soldiers.ToArray();
            SoldierState[] mongols = soldiers.Where(s => s.CivilizationId == 1).ToArray();
            SoldierState[] chinese = soldiers.Where(s => s.CivilizationId == 2).ToArray();

            Assert.That(mongols.Length, Is.EqualTo(50));
            Assert.That(chinese.Length, Is.EqualTo(50));
            Assert.That(mongols[0].TeamId, Is.Not.EqualTo(chinese[0].TeamId));
            Assert.That(soldiers.Select(s => s.Id).Distinct().Count(), Is.EqualTo(100));

            float closest = mongols.Min(m => chinese.Min(c => Vector3.Distance(m.Position, c.Position)));
            Assert.That(closest, Is.GreaterThan(60f), "Armies must start well apart");

            Vector3 mongolForward = Quaternion.Euler(0f, mongols[0].FacingDegrees, 0f) * Vector3.forward;
            Vector3 chineseForward = Quaternion.Euler(0f, chinese[0].FacingDegrees, 0f) * Vector3.forward;
            Vector3 toChinese = (chinese[0].Position - mongols[0].Position).normalized;
            Assert.That(Vector3.Dot(mongolForward, toChinese), Is.GreaterThan(0.9f));
            Assert.That(Vector3.Dot(chineseForward, -toChinese), Is.GreaterThan(0.9f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Views_MatchSimulationAndShareOneMaterialPerArmy()
        {
            SoldierView[] views = battlefield.GetComponentsInChildren<SoldierView>();
            Assert.That(views.Length, Is.EqualTo(100));

            Terrain terrain = Terrain.activeTerrain;
            foreach (SoldierState soldier in battlefield.Simulation.Soldiers.ToArray())
            {
                SoldierView view = views.Single(v => v.SoldierId == soldier.Id);
                Assert.That(Vector3.Distance(view.transform.position, soldier.Position), Is.LessThan(0.01f));
                Assert.That(soldier.Position.y, Is.EqualTo(terrain.SampleHeight(soldier.Position)).Within(0.01f));
            }

            Assert.That(views.Select(v => v.GetComponent<Renderer>().sharedMaterial).Distinct().Count(), Is.EqualTo(2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Camera_StartsIsometricAndStaysStillWithoutInput()
        {
            Vector3 start = camera.transform.position;
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(45f).Within(0.01f));
            Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(45f).Within(0.01f));
            Assert.That(Vector3.Distance(camera.transform.position, start), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator Camera_KeyboardMovesRelativeToTheView([Values(Key.W, Key.UpArrow)] Key key)
        {
            yield return HoldKeys(0.4f, key);
            Vector3 viewForward = Quaternion.Euler(0f, 45f, 0f) * Vector3.forward;
            Assert.That(cameraController.Focus.magnitude, Is.GreaterThan(3f));
            Assert.That(Vector3.Dot(cameraController.Focus.normalized, viewForward), Is.GreaterThan(0.99f));
        }

        [UnityTest]
        public IEnumerator Camera_RotatesWithQAndEAndResetsWithHome()
        {
            yield return HoldKeys(0.4f, Key.E);
            Assert.That(cameraController.Yaw, Is.GreaterThan(60f));
            yield return HoldKeys(1f, Key.Q);
            Assert.That(cameraController.Yaw, Is.LessThan(30f));
            yield return HoldKeys(0.05f, Key.Home);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(cameraController.Yaw, Is.EqualTo(45f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator Camera_ScrollZoomsWithinLimits()
        {
            float start = cameraController.Zoom;
            yield return Scroll(1f, 3);
            Assert.That(cameraController.Zoom, Is.LessThan(start));
            yield return Scroll(50f, 60);
            Assert.That(cameraController.Zoom, Is.EqualTo(cameraController.MinZoom).Within(0.05f));
            yield return Scroll(-50f, 60);
            Assert.That(cameraController.Zoom, Is.EqualTo(cameraController.MaxZoom).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator Camera_MiddleDragKeepsGrabbedGroundUnderPointer()
        {
            var pixelDelta = new Vector2(60f, 40f);
            Vector3 grabbed = GroundPoint(new Vector2(camera.pixelWidth, camera.pixelHeight) * 0.5f);
            Vector2 before = camera.WorldToScreenPoint(grabbed);

            InputSystem.QueueStateEvent(mouse, new MouseState { delta = pixelDelta }.WithButton(MouseButton.Middle));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;

            Vector2 moved = (Vector2)camera.WorldToScreenPoint(grabbed) - before;
            Assert.That(Vector2.Distance(moved, pixelDelta), Is.LessThan(1f));
        }

        [UnityTest]
        public IEnumerator Camera_CannotLeaveTheMap()
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;
                cameraController.Move(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), deltaTime: 1000f);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.That(battlefield.Simulation.Bounds.Contains(cameraController.Focus), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator Overlay_ReportsSoldierCounts()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            string text = Object.FindAnyObjectByType<PerformanceOverlay>().DisplayedText;
            Assert.That(text, Does.Contain("Soldiers: 100"));
            Assert.That(text, Does.Contain("Visible: 100"), "The default view should show both armies");
        }

        private IEnumerator HoldKeys(float seconds, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(0.1f);
        }

        private IEnumerator Scroll(float amount, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0f, amount) });
                yield return null;
            }

            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return new WaitForSecondsRealtime(1.2f);
        }

        private Vector3 GroundPoint(Vector2 screenPoint)
        {
            Ray ray = camera.ScreenPointToRay(screenPoint);
            new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance);
            return ray.GetPoint(distance);
        }
    }
}
