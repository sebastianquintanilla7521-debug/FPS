using UnityEngine;
using UnityEngine.SceneManagement;
public class RoomTransition : MonoBehaviour
{
    [SerializeField] Transform destination; [SerializeField] string destinationScene; [SerializeField] bool loadScene; [SerializeField] bool saveOnTransition; bool busy; float nextAllowed;
    void OnTriggerEnter(Collider other) { if(busy||Time.time<nextAllowed||!other.CompareTag("Player"))return;busy=true;nextAllowed=Time.time+1f;if(loadScene&&!string.IsNullOrEmpty(destinationScene)){if(saveOnTransition)GameSaveSystem.Save(other.transform,other.GetComponent<PlayerHealth>(),other.GetComponent<GameInventory>());GameSaveSystem.ContinueAfterSceneLoad=true;SceneManager.LoadSceneAsync(destinationScene);return;}if(destination){var motor=other.GetComponent<SimpleFpsMotor>();if(motor)motor.Teleport(destination.position,destination.rotation);else other.transform.SetPositionAndRotation(destination.position,destination.rotation);}if(saveOnTransition)GameSaveSystem.Save(other.transform,other.GetComponent<PlayerHealth>(),other.GetComponent<GameInventory>());busy=false; }
}
