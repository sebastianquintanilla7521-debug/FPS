using UnityEngine;
public class CheckpointSystem : MonoBehaviour
{
    [SerializeField] bool saveImmediately=true;
    void OnTriggerEnter(Collider other){if(!other.CompareTag("Player"))return;if(saveImmediately)GameSaveSystem.Save(other.transform,other.GetComponent<PlayerHealth>(),other.GetComponent<GameInventory>());}
}
