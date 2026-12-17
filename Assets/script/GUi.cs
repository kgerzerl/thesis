using UnityEngine;

public class GUi : MonoBehaviour
{

    public SimpleAgent agent;
    private float minReward = -1.0f;
    private float maxReward = 1.0f;

    
        // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    private void OnGUI()
    {
        if (GUI.Button(new Rect(10, 10, 150, 100), "Reset Agent"))
        {
            agent.EndEpisode();
        }
        // reward display
        GUI.Label(new Rect(10, 120, 300, 50), "Total Reward: " + agent.GetCumulativeReward());
        // reward range display
        GUI.Label(new Rect(10, 150, 300, 50), "Reward Range: [" + minReward + ", " + maxReward + "]");  

    }
    // Update is called once per frame
    void Update()
    {

    }
}
