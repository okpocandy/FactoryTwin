using System;
using FactoryTwin.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace FactoryTwin
{
    public enum ViewMode { Overview, Orbit, Walk, Track, ControlRoom }

    public sealed class InspectionRig : IDisposable
    {
        readonly FactoryKit hall;
        readonly Camera camera;
        readonly UniversalAdditionalCameraData cameraData;
        readonly LineView line;
        readonly InputActionMap tools = new InputActionMap("Factory");
        readonly InputAction move, point, delta, click, drag, pan, scroll;
        readonly Renderer[] roof;
        readonly Transform truss;
        readonly InputAction[] views = new InputAction[Enum.GetValues(typeof(ViewMode)).Length];
        public readonly InputAction Escape, Pause, Cycle, Clean, Confirm;
        public ViewMode Mode { get; private set; }
        public bool Intervened => click.WasPressedThisFrame() || drag.WasPressedThisFrame() ||
            Escape.WasPressedThisFrame() || Pause.WasPressedThisFrame() || move.ReadValue<Vector2>().sqrMagnitude > .001f;
        Vector3 pivot, eye;
        float yaw, pitch, range, animation;
        int follow;
        bool overRoof, cut;
        bool FirstPerson => Mode == ViewMode.Walk || Mode == ViewMode.ControlRoom;

        public InspectionRig(FactoryKit kit, Camera cam, LineView view)
        {
            hall = kit;
            camera = cam;
            cameraData = cam.GetComponent<UniversalAdditionalCameraData>();
            line = view;
            roof = kit.roof.GetComponentsInChildren<Renderer>();
            foreach (var r in roof)
                if (r.sharedMaterial == kit.finishes[(int)Finish.Steel]) truss = r.transform;
            var actions = InputSystem.actions;
            move = actions.FindAction("Player/Move", true);
            point = actions.FindAction("UI/Point", true);
            click = actions.FindAction("UI/Click", true);
            drag = actions.FindAction("UI/RightClick", true);
            pan = actions.FindAction("UI/MiddleClick", true);
            scroll = actions.FindAction("UI/ScrollWheel", true);
            delta = tools.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            for (int i = 0; i < views.Length; i++) views[i] = Key("View" + i, (i + 1).ToString());
            Escape = Key("Back", "escape");
            Pause = Key("Stop", "space");
            Cycle = Key("Next", "tab");
            Clean = Key("Photo", "h");
            Confirm = Key("Confirm", "enter");
            tools.Enable();
            Set(ViewMode.Overview, Plant.Robot);
        }

        InputAction Key(string name, string key) => tools.AddAction(name, InputActionType.Button, "<Keyboard>/" + key);
        public void Dispose() => tools.Dispose();

        public void Set(ViewMode mode, int selected)
        {
            cut |= Mode == ViewMode.ControlRoom || mode == ViewMode.ControlRoom;
            Mode = mode;
            follow = Mathf.Clamp(selected, 0, 7);
            switch (mode)
            {
                case ViewMode.Overview:
                    pivot = new Vector3(0, .7f, -.43f);
                    yaw = 0;
                    pitch = 35;
                    range = 22.3f;
                    break;
                case ViewMode.Orbit:
                    pivot = new Vector3(-2, 1, .1f);
                    yaw = 32;
                    pitch = 22;
                    range = 11;
                    break;
                case ViewMode.Walk:
                    eye = new Vector3(-7.92f, 1.68f, -1.96f);
                    yaw = 56;
                    pitch = 3;
                    break;
                case ViewMode.ControlRoom:
                    eye = new Vector3(0, 3.35f, 12.5f);
                    yaw = 180;
                    pitch = 13;
                    break;
                case ViewMode.Track:
                    pivot = line.Location(follow);
                    yaw = follow == Plant.Robot ? 34 : -25;
                    pitch = follow >= Plant.CartA ? 32 : 17;
                    range = follow == Plant.Robot ? 5.15f : 4.42f;
                    break;
            }
        }

        public void Select(int index)
        {
            follow = index;
            if (Mode == ViewMode.Track) Set(ViewMode.Track, index);
        }

        public void Title(float dt)
        {
            if (dt == 0 && !cameraData.resetHistory) cameraData.resetHistory = true;
            animation += dt;
            Vector3 pos = new Vector3(-8.58f + .21f * Mathf.Sin(animation * .29f), 2.54f + .066f * Mathf.Sin(animation * .41f), -3.72f);
            var target = new Vector3(-6.25f, 1.626f, .66f);
            camera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
            camera.fieldOfView = 41f;
            Cutaway();
        }

        public int Tick(float dt, bool interactive, bool snap)
        {
            var screenPoint = point.ReadValue<Vector2>();
            bool world = interactive && (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject());
            int pick = -1;
            if (interactive)
            {
                for (int i = 0; i < views.Length; i++)
                    if (views[i].WasPressedThisFrame()) Set((ViewMode)i, follow);
                if (world && click.WasPressedThisFrame())
                    pick = Pick(camera.ScreenPointToRay(screenPoint));
                Vector2 input = move.ReadValue<Vector2>();
                Vector2 velocity = delta.ReadValue<Vector2>();
                if (world && drag.IsPressed())
                {
                    yaw += velocity.x * .175f;
                    pitch -= velocity.y * .154f;
                    pitch = Mathf.Clamp(pitch, FirstPerson ? -69 : 5, 84);
                    if (Mode == ViewMode.Overview) Mode = ViewMode.Orbit;
                }
                Vector3 local = new Vector3(input.x, 0, input.y);
                Quaternion heading = Quaternion.Euler(0, yaw, 0);
                if (Mode == ViewMode.ControlRoom)
                {
                    eye += heading * local * (dt * 2.3f);
                    eye.x = Mathf.Clamp(eye.x, -2.9f, 2.9f);
                    eye.z = Mathf.Clamp(eye.z, 10.82f, 13.51f);
                }
                else if (Mode == ViewMode.Walk)
                {
                    var travel = heading * local * (dt * 3.35f);
                    eye = Walk(eye, new Vector3(travel.x, 0, 0));
                    eye = Walk(eye, new Vector3(0, 0, travel.z));
                }
                else
                {
                    if (world)
                    {
                        float wheel = Mathf.Clamp(scroll.ReadValue<Vector2>().y, -1, 1);
                        range = Mathf.Clamp(range * (1 - .115f * wheel), 2.1f, 30f);
                        if (pan.IsPressed()) local -= new Vector3(velocity.x, 0, velocity.y) * .29f;
                    }
                    if (local.sqrMagnitude > .0001f)
                    {
                        Mode = ViewMode.Orbit;
                        pivot += heading * local * (Mathf.Max(range * .46f, 3f) * dt);
                        pivot.x = Mathf.Clamp(pivot.x, -17, 17);
                        pivot.z = Mathf.Clamp(pivot.z, -10, 11);
                    }
                }
            }
            if (Mode == ViewMode.Track) pivot = line.Location(follow);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            float narrow = Mathf.Max(1, 1.72f / Mathf.Max(.4f, camera.aspect));
            Vector3 pos = FirstPerson ? eye : pivot - rot * Vector3.forward * (range * narrow);
            float t = snap || cut ? 1 : 1 - Mathf.Exp(-10.5f * dt);
            if ((snap || cut) && !cameraData.resetHistory) cameraData.resetHistory = true;
            cut = false;
            camera.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position, pos, t),
                Quaternion.Slerp(camera.transform.rotation, rot, t));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, FirstPerson ? 67 : Mode == ViewMode.Track ? 44 : 53, t);
            Cutaway();
            return pick;
        }

        static Vector3 Walk(Vector3 start, Vector3 delta)
        {
            Vector3 next = start + delta;
            float x = Mathf.Abs(next.x);
            if (x > 18.85f || next.z < -11.36f || next.z > 14.65f) return start;
            if (x < 10.66f && next.z > -1.45f && next.z < (next.x > -7.8f && next.x < -3.08f ? 3.35f : 2.03f)) return start;
            if (x > 11.62f && x < 16.43f && next.z > -1.18f && next.z < 2.7f) return start;
            if ((Mathf.Abs(x - 9) < .85f || Mathf.Abs(x - 14) < .85f) && next.z > -2.24f && next.z < -.82f) return start;
            if (Mathf.Abs(next.x - PlantLayout.StationX(Plant.Tester)) < .72f && next.z > -2.08f && next.z < -.93f) return start;
            if (x < 17.02f && next.z > 5.68f) return start;
            if (Mathf.Abs(x - 9) < .95f && next.z < -10) return start;
            return next;
        }

        int Pick(Ray ray)
        {
            int selected = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 size = i >= Plant.CartA ? new Vector3(1.66f, 1.18f, 1.66f) :
                    i == Plant.Robot ? new Vector3(3.42f, 3.54f, 3.76f) : new Vector3(2.61f, 2.74f, 2.48f);
                if (new Bounds(line.Location(i), size).IntersectRay(ray, out float distance) && distance < nearest)
                {
                    nearest = distance;
                    selected = i;
                }
            }
            return selected;
        }

        void Cutaway()
        {
            var p = camera.transform.position;
            bool above = p.y > 8.12f;
            if (above != overRoof)
            {
                overRoof = above;
                foreach (var r in roof)
                {
                    if (r.transform == truss)
                        r.shadowCastingMode = above ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
                    else r.enabled = !above;
                }
            }
            hall.front.gameObject.SetActive(p.z > -11.44f && !above);
            hall.back.gameObject.SetActive(p.z < 15.38f);
            hall.left.gameObject.SetActive(p.x > -19.37f);
            hall.right.gameObject.SetActive(p.x < 19.37f);
        }
    }
}
