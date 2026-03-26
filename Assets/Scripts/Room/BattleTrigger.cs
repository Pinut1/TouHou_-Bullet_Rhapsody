using UnityEngine;

public class BattleTrigger : MonoBehaviour
{
    public RoomController roomController;

    void Start()
    {
        roomController = GetComponentInParent<RoomController>();        
    }

    void OnTriggerEnter2D(Collider2D other)
    {

        Debug.Log("BattleTrigger: " + other.name);
        if (other.CompareTag("Player"))
        {
            roomController.StartBattle();
        }
        else return;
    }

    
}
