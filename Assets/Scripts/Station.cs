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
        public Vector3 foodSpot;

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
            if (s == StationState.Burnt) food = Kit.BurntModel(gear, foodSpot.x, foodSpot.y, foodSpot.z);
            else if (s != StationState.Idle) food = Kit.DishModel(dish, gear, foodSpot.x, foodSpot.y, foodSpot.z);
        }
    }
}
