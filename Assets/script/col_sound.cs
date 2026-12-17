using UnityEngine;

public class Col_sound : MonoBehaviour
{public AudioClip clip;
    private AudioSource audioSource;
    public SimpleAgent agent; // drag your agent here
void Start() {
    audioSource = GetComponent<AudioSource>();
}





private void OnCollisionEnter(Collision collision)
{
    // Έλεγχος με το ID
    if (collision.gameObject.layer == 8) // Υποθέτοντας ότι το 8 είναι το layer "Ground"
    {
        Debug.Log("Χτύπησα το έδαφος!");
    }


    // Έλεγχος με το Όνομα (πιο ευανάγνωστο)
    if (collision.gameObject.layer == LayerMask.NameToLayer("obstacle"))
    {    audioSource.PlayOneShot(clip);
        // Debug.Log("Χτύπησα εχθρό!");
         if (agent != null)
                agent.AddReward(-0.006f);





                
    }
}

}
