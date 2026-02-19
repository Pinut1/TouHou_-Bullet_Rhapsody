using UnityEngine;

public class BattleTrigger : MonoBehaviour
{
    public RoomCotroller roomController;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        roomController = GetComponentInParent<RoomCotroller>();        
    }

    // Update is called once per frame
    void Update()
    {
        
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
