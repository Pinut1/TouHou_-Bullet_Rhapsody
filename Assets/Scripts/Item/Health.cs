using UnityEngine;

public class Health : MonoBehaviour
{
    Collider2D col;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()    
    {
        col  = GetComponent<Collider2D>();   
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnTriggerEnter2D(Collider2D triggerInfo)
    {
        if(triggerInfo.gameObject.CompareTag("Player"))
        {
            Debug.Log("회복 완료");
            Destroy(gameObject);
        }
    }
}
