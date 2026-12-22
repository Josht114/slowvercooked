using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    public struct Look
    {
        public string skin, top, legs, hat, hair;
        public bool sloth;
    }

    /// <summary>A body that can walk along a path and carry dishes. Game decides what it does.</summary>
    public class Person : MonoBehaviour
    {
        public const string ChefHat = "#fffdf5";

        public readonly List<Vector2> path = new List<Vector2>(); // floor points as x, z
        public readonly List<Dish> carry = new List<Dish>();
        public Transform head;
        Transform body, legL, legR, armL, armR, hold;
        float phase;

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

        static Transform Limb(Transform parent, string hex, float x, float y, float radius, float length)
        {
            var joint = Kit.Group("Limb", parent, x, y, 0);
            Kit.Pill(joint, hex, 0, -length / 2, 0, radius, length + radius * 2);
            return joint;
        }

        void Build(Look k)
        {
            body = Kit.Group("Body", transform);
            legL = Limb(transform, k.legs, -.15f, .44f, .12f, .26f);
            legR = Limb(transform, k.legs, .15f, .44f, .12f, .26f);
            Kit.Pill(body, k.top, 0, .82f, 0, .31f, .98f);
            float arm = k.sloth ? .5f : .38f;
            armL = Limb(body, k.sloth ? k.skin : k.top, -.38f, 1.08f, .09f, arm);
            armR = Limb(body, k.sloth ? k.skin : k.top, .38f, 1.08f, .09f, arm);
            foreach (var a in new[] { armL, armR }) Kit.Ball(a, k.sloth ? "#e8d3ad" : k.skin, 0, -arm - .05f, 0, .1f);

            head = Kit.Group("Head", body, 0, 1.5f, 0);
            Kit.Ball(head, k.skin, 0, 0, 0, .32f);
            if (k.sloth)
            {
                Kit.Ball(head, "#ecd9b4", 0, -.02f, .11f, .26f, 1, .9f, .9f);
                foreach (int s in new[] { -1, 1 })
                {
                    Kit.Ball(head, "#5d4030", s * .13f, .02f, .3f, .1f, 1.35f, .75f, .5f).localRotation = Quaternion.Euler(0, 0, s * 28);
                    Kit.Ball(head, "#111111", s * .11f, .03f, .355f, .04f);
                    Kit.Ball(head, "#ffffff", s * .11f + .012f, .045f, .39f, .014f);
                }
                Kit.Ball(head, "#33231b", 0, -.06f, .36f, .055f, 1.3f, .8f, 1);
                Kit.Box(head, "#5d4030", 0, -.15f, .325f, .15f, .02f, .03f);
                Kit.Box(body, "#fffdf5", 0, .72f, .29f, .46f, .5f, .06f);
                Kit.Box(body, "#d8432e", 0, 1.14f, .24f, .5f, .1f, .1f);
            }
            else
            {
                foreach (int s in new[] { -1, 1 }) Kit.Ball(head, "#2a1c15", s * .12f, .03f, .29f, .04f);
                if (k.hair != null) Kit.Ball(head, k.hair, 0, .08f, -.06f, .34f, 1, .95f, .95f);
            }
            if (k.hat != null)
            {
                Kit.Disc(head, k.hat, 0, .36f, 0, .24f, .2f);
                if (k.hat == ChefHat) Kit.Ball(head, k.hat, 0, .52f, 0, .27f, 1, .7f, 1);
                else Kit.Box(head, k.hat, 0, .29f, .26f, .3f, .04f, .26f);
            }
            hold = Kit.Group("Hold", body, 0, .95f, .55f);
        }

        /// <summary>Turns the finished body into a golden statue.</summary>
        public void MakeStatue()
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.sharedMaterial = Kit.Gold();
            armR.localRotation = Quaternion.Euler(180, 0, 0);
        }

        public void Animate(bool moving, float dt, bool seated = false)
        {
            phase += dt * (moving ? 11 : 2);
            float swing = moving ? Mathf.Sin(phase) * 40 : 0, ease = Mathf.Min(1, dt * 14);
            void To(Transform joint, float angle) => joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(angle, 0, 0), ease);
            To(legL, seated ? -83 : swing);
            To(legR, seated ? -83 : -swing);
            To(armL, carry.Count > 0 ? -77 : seated ? -40 : -swing);
            To(armR, carry.Count > 0 ? -77 : seated ? -40 : swing);
            body.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(phase)) * .06f : Mathf.Sin(phase) * .012f, 0);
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

        public void Take(Dish d) { carry.Add(d); ShowCarry(); }
        public void Give(Dish d) { carry.Remove(d); ShowCarry(); }
        public void DropAll() { carry.Clear(); ShowCarry(); }

        void ShowCarry()
        {
            foreach (Transform t in hold) Destroy(t.gameObject);
            for (int i = 0; i < carry.Count; i++) Kit.DishModel(carry[i], hold, 0, i * .38f, 0);
        }
    }
}
