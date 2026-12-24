using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Which model to use, and the colours to give it. Leave a colour out to keep the model's own.</summary>
    public struct Look
    {
        public string model, skin, top, legs, hair, scarf, apron;

        public string Tint(string material)
        {
            switch (material)
            {
                case "Skin": return skin;
                case "Shirt": case "Knit": return top;
                case "Trousers": return legs;
                case "Hair": return hair;
                case "Scarf": return scarf;
                case "White": return apron;
                default: return null;
            }
        }
    }

    /// <summary>A body that can walk along a path and carry things. Game decides what it does.</summary>
    public class Person : MonoBehaviour
    {
        const float SeatDrop = .25f; // how far the hips sink to reach the chair

        /// <summary>A bone that swings forwards and backwards. Angles are measured from hanging straight down.</summary>
        class Joint
        {
            public Transform bone;
            public Quaternion rest;
            public float angle;
        }

        public readonly List<Vector2> path = new List<Vector2>(); // floor points as x, z
        bool carrying;
        Transform tool;
        string toolName;
        Transform model, hold, handL, handR;
        Vector3 standing;
        Joint spine, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR;
        float phase, drop;

        public Vector2 Pos
        {
            get => new Vector2(transform.position.x, transform.position.z);
            set => transform.position = new Vector3(value.x, 0, value.y);
        }

        public static Person Create(string name, Look look, Transform parent = null)
        {
            var p = new GameObject(name).AddComponent<Person>();
            p.transform.SetParent(parent, false);
            p.Build(look);
            return p;
        }

        void Build(Look look)
        {
            model = Kit.Model("Characters/" + look.model, transform, turn: 0, tint: look.Tint);
            standing = model.localPosition;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>()) bones[t.name] = t;
            Joint Find(string bone) => new Joint { bone = bones[bone], rest = Quaternion.Inverse(transform.rotation) * bones[bone].rotation };
            spine = Find("Spine");
            head = Find("Head");
            armL = Find("UpperArm.L"); foreL = Find("LowerArm.L"); handL = bones["Hand.L"];
            armR = Find("UpperArm.R"); foreR = Find("LowerArm.R"); handR = bones["Hand.R"];
            legL = Find("UpperLeg.L"); shinL = Find("LowerLeg.L");
            legR = Find("UpperLeg.R"); shinR = Find("LowerLeg.R");
            hold = Kit.Group("Hold", transform);
            phase = Random.value * 6; // so people don't breathe in step
        }

        void Bend(Joint j, float angle, float ease = 1)
        {
            j.angle = Mathf.Lerp(j.angle, angle, ease);
            j.bone.rotation = transform.rotation * Quaternion.Euler(j.angle, 0, 0) * j.rest;
        }

        /// <summary>Turns the finished body into a golden statue with a raised arm.</summary>
        public void MakeStatue()
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Kit.Mat("Gold");
                r.sharedMaterials = mats;
            }
            Bend(armR, -160);
            Bend(foreR, -185);
            Bend(armL, 12);
            Bend(foreL, -35);
        }

        public void Animate(bool moving, float dt, bool seated = false, bool eating = false)
        {
            phase += dt * (moving ? 9.5f : 2);
            float ease = Mathf.Min(1, dt * 14), swing = Mathf.Sin(phase);

            drop = Mathf.Lerp(drop, seated ? SeatDrop : 0, ease);
            float bob = moving ? Mathf.Abs(Mathf.Cos(phase)) * .035f - .02f : 0;
            model.localPosition = standing + Vector3.up * (bob - drop);

            // Parents first: each bone's angle is set from the body, not from the bone above it
            Bend(spine, moving ? 4 : eating ? 7 : swing * .8f, ease);
            Bend(head, eating ? 14 + Mathf.Sin(phase * 3) * 5 : moving ? 2 : swing * 1.2f, ease);

            if (seated) { Bend(legL, -86, ease); Bend(legR, -86, ease); Bend(shinL, 0, ease); Bend(shinR, 0, ease); }
            else if (moving)
            {
                float knee = Mathf.Cos(phase);
                Bend(legL, -swing * 30, ease); Bend(shinL, -swing * 30 + 8 + Mathf.Max(0, knee) * 48, ease);
                Bend(legR, swing * 30, ease); Bend(shinR, swing * 30 + 8 + Mathf.Max(0, -knee) * 48, ease);
            }
            else { Bend(legL, 0, ease); Bend(shinL, 0, ease); Bend(legR, 0, ease); Bend(shinR, 0, ease); }

            if (carrying) { Bend(armL, -22, ease); Bend(armR, -22, ease); Bend(foreL, -88, ease); Bend(foreR, -88, ease); }
            else if (seated)
            {
                float lift = eating ? Mathf.Max(0, Mathf.Sin(phase * 1.5f)) : 0; // fork to mouth
                Bend(armL, -38, ease); Bend(foreL, -114, ease); // hands resting on the table
                Bend(armR, -38 - lift * 12, ease); Bend(foreR, -114 - lift * 34, ease);
            }
            else
            {
                float arm = moving ? swing * 26 : 0, elbow = moving ? 24 : 9;
                Bend(armL, arm, ease); Bend(foreL, arm - elbow, ease);
                Bend(armR, -arm, ease); Bend(foreR, -arm - elbow, ease);
            }
            if (tool)
            {
                float beat = Mathf.Sin(Time.time * 16);
                bool chopping = toolName.StartsWith("Knife");
                Bend(armR, -34 - beat * 6, ease); Bend(foreR, -80 - beat * (chopping ? 16 : 6), ease);
                Bend(armL, -30, ease); Bend(foreL, -74, ease); // the other hand holds things still
                tool.position = handR.position + transform.forward * (.12f + (chopping ? 0 : beat * .06f)) + Vector3.up * .02f;
                tool.rotation = transform.rotation * Quaternion.Euler(chopping ? -beat * 14 : 12, 0, 0);
            }
            hold.position = (handL.position + handR.position) / 2 + transform.forward * .1f + Vector3.up * .05f;
        }

        /// <summary>Works with a tool in the right hand, or puts it away again when there is none.</summary>
        public void Use(string name)
        {
            if (carrying) name = null;
            if (name == toolName) return;
            toolName = name;
            if (tool) Destroy(tool.gameObject);
            tool = null;
            if (name == null) return;
            tool = Kit.Group("Tool", transform);
            Kit.Model(name, tool, turn: 0);
        }

        public void Face(Vector2 dir, float dt)
        {
            if (dir.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)), Mathf.Min(1, dt * 12));
        }

        /// <summary>Follows the path; true once the end is reached.</summary>
        public bool Walk(float speed, float dt)
        {
            if (path.Count == 0) { Animate(false, dt); return true; }
            Vector2 to = path[0] - Pos;
            if (to.magnitude <= speed * dt) { Pos = path[0]; path.RemoveAt(0); }
            else { Pos += to.normalized * speed * dt; Face(to, dt); }
            Animate(true, dt);
            return false;
        }

        /// <summary>Shows what is being carried, stacked or side by side.</summary>
        public void ShowHeld(List<Item> held)
        {
            carrying = held.Count > 0;
            foreach (Transform t in hold) Destroy(t.gameObject);
            bool sideBySide = held.Count > 1 && held[0].Loose;
            for (int i = 0; i < held.Count; i++)
            {
                float step = held[i].kind == Item.Kind.Dirty ? .07f : held[i].plate && held[i].parts.Count == 0 ? .04f : .33f;
                held[i].Show(hold, sideBySide ? new Vector3((i - (held.Count - 1) / 2f) * .24f, 0, i % 2 * .12f) : new Vector3(0, i * step, 0));
            }
        }
    }
}
