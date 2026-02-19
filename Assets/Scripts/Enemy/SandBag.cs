using UnityEngine;

public class SandBag : Enemy
{
    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);

        Debug.Log("SandBag Take Damage");

        GetComponent<SpriteRenderer>().color = Color.red;
    }   
}
