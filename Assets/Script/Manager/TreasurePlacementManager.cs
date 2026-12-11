using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class TreasurePlacementManager : MonoBehaviour
{
    [SerializeField] private TreasurePickup treasurePrefab;
    [SerializeField, Min(0)] private int treasureCount = 3;

    private void Start()
    {
        if (treasureCount <= 0)
            return;

        if (treasurePrefab == null)
        {
            Debug.LogWarning("Assign a treasure prefab to the placement manager.", this);
            return;
        }

        var scene = gameObject.scene;
        var spots = new List<TreasureSpot>();
        foreach (TreasureSpot spot in FindObjectsByType<TreasureSpot>())
        {
            if (spot.isActiveAndEnabled && spot.gameObject.scene == scene)
                spots.Add(spot);
        }

        int count = Mathf.Min(treasureCount, spots.Count);
        if (count < treasureCount)
        {
            Debug.LogWarning(
                $"Requested {treasureCount} treasures, but found only {count} active spots in {scene.name}.", this);
        }

        for (int i = 0; i < count; i++)
        {
            int selectedIndex = Random.Range(i, spots.Count);
            TreasureSpot selected = spots[selectedIndex];
            spots[selectedIndex] = spots[i];
            spots[i] = selected;

            Transform spot = selected.transform;
            TreasurePickup treasure = Instantiate(treasurePrefab, spot.position, spot.rotation);
            if (treasure.gameObject.scene != scene)
                SceneManager.MoveGameObjectToScene(treasure.gameObject, scene);
        }
    }
}
