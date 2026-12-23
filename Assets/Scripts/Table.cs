using UnityEngine;

namespace Slovercooked
{
    /// <summary>A table with one chair. The customer sits on the kitchen side, facing the camera.</summary>
    public class Table : MonoBehaviour
    {
        [System.NonSerialized] public Customer customer;
        [System.NonSerialized] public bool dirty;
        const float Top = .812f; // height of the tablecloth
        GameObject plate;

        public Vector2 Pos => new Vector2(transform.position.x, transform.position.z);

        public void ShowFood(Dish d) { Clear(); plate = Kit.DishModel(d, transform, 0, Top, .34f); }
        public void MakeDirty() { Clear(); dirty = true; plate = Kit.Model("DirtyPlate", transform, 0, Top, .34f).gameObject; }
        public void Clear() { dirty = false; if (plate) Destroy(plate); plate = null; }
    }
}
