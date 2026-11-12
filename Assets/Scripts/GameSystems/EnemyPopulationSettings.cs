using UnityEngine;

/// <summary>Optional scene-level cap override. Leave one instance in the gameplay scene.</summary>
public class EnemyPopulationSettings : MonoBehaviour
{
    [SerializeField, Min(1)] int maximumActiveEnemies = 12;
    void Awake() { EnemyPopulationBudget.GlobalLimit = Mathf.Max(1, maximumActiveEnemies); }
}
