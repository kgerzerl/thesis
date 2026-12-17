using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
// using System.Diagnostics;

public class SimpleAgent : Agent
{
public GameObject target;
public GameObject agv_withBase;
public ArticulationBody Robot;
public ArticulationBody leftWheel;
public ArticulationBody rightWheel;
public bool isTraining = true;
public int numSamples = 1024;
private AudioSource targetAudioSource;

private UnityEngine.Object[] speakerClips;
private Renderer targetSpeakerRenderer;
private Renderer targetSpeakerChildRenderer;
private int stepCounter = 0;
private float totalReward = 0f;

public float wheelRadius = 0.03f;
public float trackWidth = 0.288f;
public float forceMu = 10f;

public LayerMask obstacleLayer;

private float previousDistance = float.MaxValue;
int maxAttempts = 2000;


[Header("Evaluation")]
// public bool isTraining = true;
public int evaluationEpisodes = 100;

private int evalEpisodeCount = 0;
private int successCount = 0;
private int collisionCount = 0;
private int fallCount = 0;

private float rewardSum = 0f;
private int stepSum = 0;
private void ResetTargetPosition()

{
    float radius = 0.5f;
    int maxAttempts = 2000;

    for (int i = 0; i < maxAttempts; i++)
    {
        float x = UnityEngine.Random.Range(-4.0f, 4.0f);
        float z = UnityEngine.Random.Range(-4.0f, 4.0f);

        Vector3 newPos = new Vector3(x, 1.5f, z);

        // Only check obstacle layer
        if (!Physics.CheckSphere(newPos, radius, obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            target.transform.position = newPos;
            return;
        }
    }

    Debug.LogWarning("Could not find empty position!");
}
private void ResetRObotPosition()
{
    // random position
	for (int i =0; i<maxAttempts; i++) {

		float x = UnityEngine.Random.Range(-4.0f, 4.0f);
		float z = UnityEngine.Random.Range(-2.0f, 2.0f);
		agv_withBase.transform.position = new Vector3(x, 0.0f,z);
		ArticulationBody root = Robot.GetComponent<ArticulationBody>();

		Vector3 worldPos = new Vector3(x, 0.0f, z);
		Quaternion worldRot = Quaternion.identity;

		root.TeleportRoot(worldPos, worldRot);

		root.linearVelocity = Vector3.zero;
		root.angularVelocity = Vector3.zero;
		// Check for collisions with obstacles
		Collider robotCol = Robot.GetComponent<Collider>();
		Collider[] hits = Physics.OverlapBox(
			robotCol.bounds.center,
			robotCol.bounds.extents,
			Robot.transform.rotation,
			obstacleLayer,
			QueryTriggerInteraction.Ignore
		);
		if (hits.Length == 0)
		{
			return; // Found a valid position
		}
	}
	// also get articualtion bobdy 

    return;
}

private AudioClip beepClip;
public void Start()
    {
    ResetTargetPosition();
    ResetRObotPosition();
    
    // Enable Heuristic mode for manual control
    // var behaviorParams = GetComponent<BehaviorParameters>();
    // if (behaviorParams != null)
    // {
    //     behaviorParams.BehaviorType = BehaviorType.HeuristicOnly;
    //     Debug.Log("Set BehaviorType to HeuristicOnly");
    // }
    
	// get onl;y ome
	beepClip = Resources.Load<AudioClip>("Audio/be");
    if (isTraining) {
			speakerClips = Resources.LoadAll("Audio/SpeakerC/Train");
			Debug.Log("Loaded train audio clips for speaker C.");
		} else {
			
			speakerClips = Resources.LoadAll("Audio/SpeakerC/Test");
			Debug.Log("Loaded test audio clips for speaker C.");	
		}
    // Debug.Log("Start called");
    targetAudioSource = target.GetComponent<AudioSource>();

    targetSpeakerRenderer = target.GetComponent<Renderer>();
	targetSpeakerRenderer.material.color = Color.green;
	targetSpeakerChildRenderer = target.transform.GetChild(0).gameObject.GetComponent<Renderer>();
	targetSpeakerChildRenderer.material.color = Color.green;

    }

public void Update()
	{
	if (!targetAudioSource.isPlaying) {
			int clipIndex = 0; //UnityEngine.Random.Range(0, speakerClips.Length/2);
			AudioClip clip = (AudioClip)speakerClips[clipIndex];
			targetAudioSource.clip = clip;
			targetAudioSource.Play();
			// Debug.Log("Playing clip: " + clip.name);
		}
	}
public override void OnEpisodeBegin()
    {
	previousDistance = Vector3.Distance(Robot.transform.position, target.transform.position);
    stepCounter = 0;
	totalReward = 0;
    ResetTargetPosition();
    ResetRObotPosition();
    Debug.Log("Episode Begin");
    }   

public override void CollectObservations(VectorSensor sensor)
    {
        float[] audioDataLeft = new float[numSamples];
		float[] audioDataRight = new float[numSamples];
		AudioListener.GetOutputData(audioDataLeft, 0);
		AudioListener.GetOutputData(audioDataRight, 1);

		// sensor.AddObservation(audioDataLeft);
		// sensor.AddObservation(audioDataRight);
		
		float[] leftMagnitude = Compute512FftMagnitudes(audioDataLeft);
		float[] rightMagnitude = Compute512FftMagnitudes(audioDataRight);

		for (int i = 0; i < leftMagnitude.Length; i++)
		{
			leftMagnitude[i] = Mathf.Log(1f + leftMagnitude[i]);
		}
		for (int i = 0; i < rightMagnitude.Length; i++)
		{
			rightMagnitude[i] = Mathf.Log(1f + rightMagnitude[i]);
		}
		NormalizeInPlace(audioDataLeft);
		NormalizeInPlace(audioDataRight);
		sensor.AddObservation(audioDataLeft);
		sensor.AddObservation(audioDataRight);
		sensor.AddObservation(leftMagnitude);
		sensor.AddObservation(rightMagnitude);
		// TOTAL INPUT VECTOR SIZE = 1024 + 1024 + 512 + 512 = 4096
    }

    private float[] Compute512FftMagnitudes(float[] input)
    {
        int n = input.Length;
        double[] real = new double[n];
        double[] imag = new double[n];

        for (int i = 0; i < n; ++i)
        {
            real[i] = input[i];
            imag[i] = 0.0;
        }

        int j = 0;
        for (int i = 1; i < n; ++i)
        {
            int bit = n >> 1;
            while (j >= bit)
            {
                j -= bit;
                bit >>= 1;
            }
            j += bit;

            if (i < j)
            {
                double swapReal = real[i];
                double swapImag = imag[i];
                real[i] = real[j];
                imag[i] = imag[j];
                real[j] = swapReal;
                imag[j] = swapImag;
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double angle = -2.0 * Math.PI / len;
            double wlenReal = Math.Cos(angle);
            double wlenImag = Math.Sin(angle);

            for (int i = 0; i < n; i += len)
            {
                double wReal = 1.0;
                double wImag = 0.0;
                int halfLen = len / 2;

                for (int k = 0; k < halfLen; ++k)
                {
                    double uReal = real[i + k];
                    double uImag = imag[i + k];
                    double vReal = real[i + k + halfLen] * wReal - imag[i + k + halfLen] * wImag;
                    double vImag = imag[i + k + halfLen] * wReal + real[i + k + halfLen] * wImag;

                    real[i + k] = uReal + vReal;
                    imag[i + k] = uImag + vImag;
                    real[i + k + halfLen] = uReal - vReal;
                    imag[i + k + halfLen] = uImag - vImag;

                    double nextWReal = wReal * wlenReal - wImag * wlenImag;
                    double nextWImag = wReal * wlenImag + wImag * wlenReal;
                    wReal = nextWReal;
                    wImag = nextWImag;
                }
            }
        }

		float[] magnitudes = new float[input.Length];

		for (int i = 0; i < magnitudes.Length; i++)
		{
			magnitudes[i] = (float)Math.Sqrt((float)(real[i] * real[i] + imag[i] * imag[i]));
		}

        return magnitudes;
    }
	private void NormalizeInPlace(float[] x)
		{
			float sum = 0f;

			for (int i = 0; i < x.Length; i++)
				sum += x[i] * x[i];

			float rms = Mathf.Sqrt(sum / x.Length) + 1e-8f;

			for (int i = 0; i < x.Length; i++)
				x[i] /= rms;
		}

	private float EstimateDelay(float[] left, float[] right, int maxLag = 32)
		{
		float best = float.MinValue;
		int bestLag = 0;

		for (int lag = -maxLag; lag <= maxLag; lag++)
		{
			float corr = 0f;

			for (int i = 0; i < left.Length; i++)
			{
				int j = i + lag;
				if (j >= 0 && j < right.Length)
					corr += left[i] * right[j];
			}

			if (corr > best)
			{
				best = corr;
				bestLag = lag;
			}
		}

		return (float)bestLag / maxLag;
		}
private void RobotInput(float speed, float rotSpeed) // m/s and rad/s
        {
			// Ensure symmetric clamping for forward/backward and left/right
			// speed = Mathf.Clamp(speed, -maxLinearSpeed, maxLinearSpeed);
			// rotSpeed = Mathf.Clamp(rotSpeed, -maxRotationalSpeed, maxRotationalSpeed);
			// If robot's physical forward is opposite command convention, flip sign
			
            float wheel1Rotation = (speed / wheelRadius);
            float wheel2Rotation = wheel1Rotation;
            float wheelSpeedDiff = ((rotSpeed * trackWidth) / wheelRadius);
            if (rotSpeed != 0)
            {
                wheel1Rotation = (wheel1Rotation + (wheelSpeedDiff / 1)) * Mathf.Rad2Deg;
                wheel2Rotation = (wheel2Rotation - (wheelSpeedDiff / 1)) * Mathf.Rad2Deg;
            }
            else
            {
                wheel1Rotation *= Mathf.Rad2Deg;
                wheel2Rotation *= Mathf.Rad2Deg;
            }
            SetSpeed(leftWheel, wheel1Rotation);
            SetSpeed(rightWheel, wheel2Rotation);
        }
		private void SetSpeed(ArticulationBody joint, float wheelSpeed = float.NaN)
        {
            ArticulationDrive drive = joint.xDrive;
            
			drive.targetVelocity = wheelSpeed;
            
            joint.xDrive = drive;
        }
// private void OnCollisionEnter(Collision collision)
// {
// 	//Debug.Log("test");
//     if (collision.gameObject.layer == LayerMask.NameToLayer("obstacle"))
//     {
//         AddReward(-1f);
// 		FinishEpisode(true);
//         // EndEpisode();
//     }
// }
public override void OnActionReceived(ActionBuffers actions)
{
		//float speed = Mathf.Clamp01(actions.ContinuousActions[0]) * forceMu;
        // float speed = actions.ContinuousActions[0]*forceMu;
        // float rotation = actions.ContinuousActions[1]*forceMu; // scale down rotation to prevent instability
		int moveAction = actions.DiscreteActions[0];
		int rotateAction = actions.DiscreteActions[1];

		float speed = 0f;
		float rotation = 0f;

		// Movement
		switch (moveAction)
		{
			case 0: speed = 0f; break;                  // stop
			case 1: speed = 1f * forceMu; break;        // forward
			case 2: speed = -1f * forceMu; break;       // backward
		}

		// Rotation
		switch (rotateAction)
		{
			case 0: rotation = 0f; break;               // no turn
			case 1: rotation = -1f * forceMu; break;    // left
			case 2: rotation = 1f * forceMu; break;     // right
		}
		RobotInput(speed,rotation);

        float distanceToTarget = Vector3.Distance(Robot.transform.position, target.transform.position);
		Vector2 robotPos = new Vector2(Robot.transform.position.x, Robot.transform.position.z);
		Vector2 targetPos = new Vector2(target.transform.position.x, target.transform.position.z);
		float distance = Vector2.Distance(robotPos, targetPos);

		// Reached target
		if (distance < 1.0f) {
			SetReward(1.0f);
			Debug.Log("Reward 1.0 for reaching target speaker.");
			totalReward += 1.0f;
			Debug.Log("Completed episode in " + stepCounter + " steps.");
			Debug.Log("Total reward = " + totalReward);
			FinishEpisode(true);
			// EndEpisode();
			stepCounter = 0;
			totalReward = 0;
		}
		if (Robot.transform.position.y < -1.0f) {
			SetReward(-1.0f);
			Debug.Log("Reward -1.0 for falling off platform.");
			//totalReward += -5.0f;
			Debug.Log("Completed episode in " + stepCounter + " steps.");
			Debug.Log("Total reward = " + totalReward);
			FinishEpisode(false);
			// EndEpisode();
			stepCounter = 0;
			totalReward = 0;
		}
		if(stepCounter >= 8000) {
			SetReward(-1.0f);
			Debug.Log("Reward -1.0 for exceeding step limit.");
			//totalReward += -5.0f;
			Debug.Log("Completed episode in " + stepCounter + " steps.");
			Debug.Log("Total reward = " + totalReward);
			FinishEpisode(false);
			// EndEpisode();
			stepCounter = 0;
			totalReward = 0;
		}
		distanceToTarget = Vector3.Distance(Robot.transform.position, target.transform.position);

		// if (distanceToTarget < previousDistance)
		// {
		// 	AddReward(+0.0002f);
		// }
		// else
		// {
		// 	AddReward(-0.0002f);
		// }

		previousDistance = distanceToTarget;
		float checkRadius = 0.4f;

				
		
		++stepCounter;
		totalReward += -0.0001f;
		AddReward(-0.0001f);
		// SetReward(-0.0001f);
        
}


private void FinishEpisode(bool success)
{
    if (!isTraining)
    {
        evalEpisodeCount++;

        if (success)
            successCount++;

        rewardSum += GetCumulativeReward();
        stepSum += stepCounter;
		Debug.Log($"Episode {evalEpisodeCount} finished. Success: {success}. Reward: {GetCumulativeReward():F3}. Steps: {stepCounter}");
        if (evalEpisodeCount >= evaluationEpisodes)
        {
            Debug.Log("========== Evaluation Finished ==========");
            Debug.Log($"Episodes          : {evalEpisodeCount}");
            Debug.Log($"Success Rate      : {(float)successCount / evalEpisodeCount:P2}");
            Debug.Log($"Average Reward    : {rewardSum / evalEpisodeCount:F3}");
            Debug.Log($"Average Steps     : {(float)stepSum / evalEpisodeCount:F1}");
            Debug.Log($"Collisions        : {collisionCount}");
            Debug.Log($"Falls             : {fallCount}");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    EndEpisode();
}

// public override void Heuristic(in ActionBuffers actionsOut)
// 	{
// 		ActionSegment<float> continuousActionsOut = actionsOut.ContinuousActions;
// 		continuousActionsOut[0] = Input.GetAxis("Vertical");
// 		continuousActionsOut[1] = Input.GetAxis("Horizontal");
// 	}


// }
public override void Heuristic(in ActionBuffers actionsOut)
{
    var discreteActions = actionsOut.DiscreteActions;

    // Movement (branch 0)
    if (Input.GetAxis("Vertical") > 0.1f)
        discreteActions[0] = 1; // forward
    else if (Input.GetAxis("Vertical") < -0.1f)
        discreteActions[0] = 2; // backward
    else
        discreteActions[0] = 0; // stop

    // Rotation (branch 1)
    if (Input.GetAxis("Horizontal") > 0.1f)
        discreteActions[1] = 2; // right
    else if (Input.GetAxis("Horizontal") < -0.1f)
        discreteActions[1] = 1; // left
    else
        discreteActions[1] = 0; // no turn
}
}



// Collider robotCol = Robot.GetComponent<Collider>();

// 		Collider[] hits = Physics.OverlapBox(
// 			robotCol.bounds.center,
// 			robotCol.bounds.extents,
// 			Robot.transform.rotation,
// 			obstacleLayer
// 		);

// 		if (hits.Length > 0)
// 		{
// 			AddReward(-0.01f);
// 			// EndEpisode();
// 		}






// +----------------------------------------+              +---------------------------------------+
// |          UNITY (C# Client)             |              |         PYTHON (Training Server)      |
// |                                        |              |                                       |
// |  +----------------------------------+  |  WebSockets  |  +---------------------------------+  |
// |  |     Environment Simulation       |  |<============>|  |     ML-Agents Python API      |  |
// |  |  (Robot, Speakers, Obstacles)    |  |  (gRPC /     |  |  (Communicator / Environment)   |  |
// |  +----------------------------------+  |   Protobuf)  |  +---------------------------------+  |
// |                   ||                   |              |                  ||                   |
// |                   \/                   |              |                  \/                   |
// |  +----------------------------------+  |              |  +---------------------------------+  |
// |  |       Agent & Academy Core       |  |              |  |         PPO + LSTM Engine       |  |
// |  | (Collects Obs, Executes Actions) |  |              |  |    (PyTorch Policy Inference)   |  |
// |  +----------------------------------+  |              |  +---------------------------------+  |
// +----------------------------------------+              +----------------------------------------+