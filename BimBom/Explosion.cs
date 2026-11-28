using UnityEngine;

public class Explosion : MonoBehaviour
{
    public float Radius;
    public float Force;

    public GameObject effect;

    public bool BimBom = false;



    private void OnCollisionEnter(Collision other) {
        Explode();
    }
    public void Explode()
    {
        Collider[] overlappedColliders = Physics.OverlapSphere(transform.position,Radius);

        for (int i = 0; i < overlappedColliders.Length; i++)
        {
            Rigidbody rigidbody = overlappedColliders[i].attachedRigidbody;
            if (rigidbody)
            {
                rigidbody.AddExplosionForce(Force, transform.position,Radius);
            }
        }

        Destroy(gameObject);
        GameObject eff = Instantiate(effect, transform.position, Quaternion.identity);
        Destruct(eff);
    }

    private void Update() {
        if (BimBom)
        {
            Explode();
        }
    }



    private void Destruct(GameObject obj, float delayInSeconds = 2f)
    {
        Destroy(obj, delayInSeconds);
    }

    private void OnDrawGizmos() {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, Radius);
    }

}