using UnityEngine;

namespace Slovercooked
{
    public enum StationState { Idle, Cooking, Ready, Burnt }

    /// <summary>A grill, soup pot or pizza oven on the kitchen counter.</summary>
    public class Station : MonoBehaviour
    {
        public Dish dish;
        public int neededLevel;
        public Transform gear;
        public Vector3 cookSpot, readySpot;

        [System.NonSerialized] public StationState state;
        [System.NonSerialized] public float time;
        GameObject food;

        public float X => transform.position.x;

        public void Set(StationState s)
        {
            state = s;
            time = 0;
            if (food) Destroy(food);
            food = null;
            if (s == StationState.Cooking && dish == Dish.Burger) food = Show("Patties", cookSpot);
            else if (s == StationState.Cooking && dish == Dish.Pizza)
            {
                food = Show("PizzaBaking", cookSpot);
                food.transform.localScale *= .72f; // small enough for the oven's mouth
            }
            else if (s == StationState.Ready) food = Show(dish.ToString(), readySpot);
            else if (s == StationState.Burnt) food = Show("Burnt", readySpot);
        }

        GameObject Show(string model, Vector3 at) => Kit.Model(model, gear, at.x, at.y, at.z).gameObject;
    }
}
