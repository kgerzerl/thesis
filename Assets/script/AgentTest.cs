using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class ListeningAgentTest : Agent
{
    public GameObject speakerA;
	public GameObject speakerB;
	public GameObject speakerC;
	
	public GameObject targetSpeaker;
	public GameObject Plane;

	public bool isTraining = false;
	public int maxSpeakerClips = 0;
	public int numSamples = 1024;
	public float forceMultiplier = 10;
	public float minimumDistance = 4.0f;
    public bool humanControl = false;

	// Toggle to invert forward/backward command sign if motors are reversed
	public bool invertForward = true;
	























	public GameObject Robot;
	public ArticulationBody robotRootArticulation;


	public GameObject wheel1;
    public GameObject wheel2;
	private ArticulationBody wA1;
    private ArticulationBody wA2;


        public float maxLinearSpeed = 2; //  m/s
        public float maxRotationalSpeed = 1;//
        public float wheelRadius = 0.033f; //meters
        public float trackWidth = 0.288f; // meters Distance between tyres
        public float forceLimit = 10;
        public float damping = 10;

        //private RotationDirection direction;
    private Object[] speakerAClips;
    private Object[] speakerBClips;
    private Object[] speakerCClips;
    private AudioSource speakerAAudioSource;
    private AudioSource speakerBAudioSource;
    private AudioSource speakerCAudioSource;
    private Renderer targetSpeakerRenderer;
    private Renderer targetSpeakerChildRenderer;
    
    public int stepCounter = 0;
    public float totalReward = 0;
		private float lastDistanceToTarget;



	void Start(){

		wA1 = wheel1.GetComponent<ArticulationBody>();
        wA2 = wheel2.GetComponent<ArticulationBody>();
		wA1 = wheel1.GetComponent<ArticulationBody>();
        wA2 = wheel2.GetComponent<ArticulationBody>();
        SetParameters(wA1);
        SetParameters(wA2);
		if (isTraining) {
			speakerAClips = Resources.LoadAll("Audio/SpeakerA/Train");
			Debug.Log("Loaded train audio clips for speaker A.");
			speakerBClips = Resources.LoadAll("Audio/SpeakerB/Train");
			Debug.Log("Loaded train audio clips for speaker B.");
			speakerCClips = Resources.LoadAll("Audio/SpeakerC/Train");
			Debug.Log("Loaded train audio clips for speaker C.");
		} else {
			speakerAClips = Resources.LoadAll("Audio/SpeakerA/Test");
			Debug.Log("Loaded test audio clips for speaker A.");
			speakerBClips = Resources.LoadAll("Audio/SpeakerB/Test");
			Debug.Log("Loaded test audio clips for speaker B.");
			speakerCClips = Resources.LoadAll("Audio/SpeakerC/Test");
			Debug.Log("Loaded test audio clips for speaker C.");	
		}
	
		if (maxSpeakerClips > 0) {
			Object[] tempA = new Object[maxSpeakerClips];
			Object[] tempB = new Object[maxSpeakerClips];
			Object[] tempC = new Object[maxSpeakerClips];
			for (int i = 0; i < maxSpeakerClips; ++i) {
				tempA[i] = speakerAClips[i];
				tempB[i] = speakerBClips[i];
				tempC[i] = speakerCClips[i];
			}
			speakerAClips = tempA;
			speakerBClips = tempB;
			speakerCClips = tempC;
		}

		speakerAAudioSource = speakerA.GetComponent<AudioSource>();
		speakerBAudioSource = speakerB.GetComponent<AudioSource>();
		speakerCAudioSource = speakerC.GetComponent<AudioSource>();

		targetSpeakerRenderer = targetSpeaker.GetComponent<Renderer>();
		targetSpeakerRenderer.material.color = Color.green;
		targetSpeakerChildRenderer = targetSpeaker.transform.GetChild(0).gameObject.GetComponent<Renderer>();
		targetSpeakerChildRenderer.material.color = Color.green;

	

	}
	public void InitAgent() {
Transform parent = robotRootArticulation.transform.parent;

Vector3 localPos = new Vector3(
    Random.Range(-2f, 2f),
    0f,
    2f
);

Quaternion localRot = Quaternion.identity;

// Convert to world space
Vector3 worldPos = parent.TransformPoint(localPos);
Quaternion worldRot = parent.rotation * localRot;
robotRootArticulation.TeleportRoot(worldPos, worldRot);

robotRootArticulation.linearVelocity = Vector3.zero;
robotRootArticulation.angularVelocity = Vector3.zero;
	}
public void InitSpeakers() {
		// Spawn speakers in random locations
		speakerA.transform.position = new Vector3(Random.Range(-4.0f, 4.0f),
													   0.5f,
											           Random.Range(-4.0f, 4.0f));
		speakerB.transform.position = new Vector3(Random.Range(-4.0f, 4.0f),
											           0.5f,
											           Random.Range(-4.0f, 4.0f));
		speakerC.transform.position = new Vector3(Random.Range(-4.0f, 4.0f),
											           0.5f,
											           Random.Range(-4.0f, 4.0f));
	}

	public override void CollectObservations(VectorSensor sensor) {
		// Construct audio data inputs
		float[] audioDataLeft = new float[numSamples];
		float[] audioDataRight = new float[numSamples];
		AudioListener.GetOutputData(audioDataLeft, 0);
		AudioListener.GetOutputData(audioDataRight, 1);
		float[] audioData = new float[2 * numSamples];
		for (int i = 0; i < numSamples; ++i) {
			audioData[i] = audioDataLeft[i];
		}
		for (int i = numSamples; i < 2 * numSamples; ++i) {
			audioData[i] = audioDataRight[i - numSamples];
		}
		// Contrust speaker vector inputs
		//float[] speakerVector = GetSpeakerVector();
		// Add audio data observation
		sensor.AddObservation(audioData);
		// Add observation for target speaker
		// sensor.AddObservation(speakerVector);
		// TOTAL INPUT VECTOR SIZE = (numSamples * 2) + 3
		// e.g. 2048 + 3 = 2051
	}
	


	public override void OnEpisodeBegin() {
		stepCounter = 0;
				totalReward = 0;
		// Spawn agent in a random location with zero momentum
		InitAgent();
		// Spawn speakers in random locations
		InitSpeakers();
		// Repeat until speakers are further apart than a minimum distance
		float distanceAtoB = Vector3.Distance(speakerA.transform.position, speakerB.transform.position);
		float distanceAtoC = Vector3.Distance(speakerA.transform.position, speakerC.transform.position);
		float distanceBtoC = Vector3.Distance(speakerB.transform.position, speakerC.transform.position);
		float distanceAtoAgent = Vector3.Distance(speakerA.transform.position, this.transform.position);
		float distanceBtoAgent = Vector3.Distance(speakerB.transform.position, this.transform.position);
		float distanceCtoAgent = Vector3.Distance(speakerC.transform.position, this.transform.position);
		while (distanceAtoB < minimumDistance || distanceAtoC < minimumDistance || distanceBtoC < minimumDistance || distanceAtoAgent < minimumDistance || distanceBtoAgent < minimumDistance || distanceCtoAgent < minimumDistance) {
			InitSpeakers();
			distanceAtoB = Vector3.Distance(speakerA.transform.position, speakerB.transform.position);
			distanceAtoC = Vector3.Distance(speakerA.transform.position, speakerC.transform.position);
			distanceBtoC = Vector3.Distance(speakerB.transform.position, speakerC.transform.position);
			distanceAtoAgent = Vector3.Distance(speakerA.transform.position, this.transform.position);
			distanceBtoAgent = Vector3.Distance(speakerB.transform.position, this.transform.position);
			distanceCtoAgent = Vector3.Distance(speakerC.transform.position, this.transform.position);
		}    

		lastDistanceToTarget = Vector3.Distance(Robot.transform.position, targetSpeaker.transform.position);
		Plane.GetComponent<Renderer>().material.color= Color.grey;

	}

	// 	public override void Heuristic(in ActionBuffers actionsOut) {
		
	// 	ActionSegment<float> continuousActionsOut = actionsOut.ContinuousActions;
	// 	if (humanControl) {
	// 		continuousActionsOut[0] = -Input.GetAxis("Horizontal");
	// 		continuousActionsOut[1] = -Input.GetAxis("Vertical");
	// 	} else {
	// 		continuousActionsOut[0] = Random.Range(-1.0f, 1.0f);
	// 		continuousActionsOut[1] = Random.Range(-1.0f, 1.0f);
	// 	}
	// }

	 private void SetParameters(ArticulationBody joint)
        {
            ArticulationDrive drive = joint.xDrive;
            drive.forceLimit = forceLimit;
            drive.damping = damping;
            joint.xDrive = drive;
        }
		private Vector3 lastVelocityArt;
	public override void OnActionReceived(ActionBuffers actions) {

		// use discrete actions
		float speed = actions.DiscreteActions[0] switch
		{
			0 => 0f,
			1 => maxLinearSpeed,
			2 => -maxLinearSpeed,
			_ => 0f
		};

		float rotSpeed = actions.DiscreteActions[1] switch
		{
			0 => 0f,
			1 => maxRotationalSpeed,
			2 => -maxRotationalSpeed,
			_ => 0f
		};
		
		// float moveDirection = actions.ContinuousActions[0];
    	// float turnDirction = actions.ContinuousActions[1];

		// float inputSpeed = Mathf.Clamp(moveDirection, -1f, 1f) * maxLinearSpeed;
		// float inputRotationSpeed = Mathf.Clamp(turnDirction, -1f, 1f) * maxRotationalSpeed;

		// Log actions periodically during training to help debug lack of backward motion
	
		//float speed = actions.ContinuousActions[0] * maxLinearSpeed;
		//float rot = actions.ContinuousActions[1] * maxRotationalSpeed;


        
			
            // float inputSpeed;
            // float inputRotationSpeed;
		
            // if (moveDirection > 0)
            // {
            //     inputSpeed = maxLinearSpeed;
            // }
            // else if (moveDirection < 0)
            // {
            //     inputSpeed = maxLinearSpeed * -1;
            // }
            // else
            // {
            //     inputSpeed = 0;
            // }

            // if (turnDirction > 0)
            // {
            //     inputRotationSpeed = maxRotationalSpeed;
            // }
            // else if (turnDirction < 0)
            // {
            //     inputRotationSpeed = maxRotationalSpeed * -1;
            // }
            // else
            // {
            //     inputRotationSpeed = 0;
            // }

		RobotInput(speed,rotSpeed);
		
		// Rewards
		float distanceToTarget = Vector3.Distance(Robot.transform.position, targetSpeaker.transform.position);
		// Reached target
		if (distanceToTarget < 1.4f) {
			Plane.GetComponent<Renderer>().material.color= Color.green;

			SetReward(2.0f);
			Debug.Log("Reward 1.0 for reaching target speaker.");
			totalReward = 2.0f;
			Debug.Log("Completed episode in " + stepCounter + " steps.");
			Debug.Log("Total reward = " + totalReward);
			EndEpisode();
			stepCounter = 0;
			totalReward = 0;
		}
		GameObject[] speakers = {speakerA, speakerB, speakerC};
		for (int i = 0; i < speakers.Length; ++i) {
			float distanceToSpeaker = Vector3.Distance(Robot.transform.position, speakers[i].transform.position);
			if (distanceToSpeaker < 1.4f) {
				// Reached another speaker that is not the target
				Plane.GetComponent<Renderer>().material.color= Color.red;
				SetReward(-2.0f);
				Debug.Log("Reward -1.0 for reaching wrong speaker.");
				totalReward += -2.0f;
				Debug.Log("Completed episode in " + stepCounter + " steps.");
				Debug.Log("Total reward = " + totalReward);
				EndEpisode();
				stepCounter = 0;
				totalReward = 0;
			}
		}
		// Fell off platform
		if (Robot.transform.position.y < -1.0f) {
			Plane.GetComponent<Renderer>().material.color= Color.red;
			//AddReward(-5.0f);
			Debug.Log("Reward -1.0 for falling off platform.");
			//totalReward += -5.0f;
			Debug.Log("Completed episode in " + stepCounter + " steps.");
			Debug.Log("Total reward = " + totalReward);
			EndEpisode();
			stepCounter = 0;
			totalReward = 0;
		}
		// Small negative reward for every step
		
		++stepCounter;
		totalReward += -0.0001f;
		SetReward(-0.001f);
		// if(stepCounter>2){
		// float diff = lastDistanceToTarget - distanceToTarget;
		// //SetReward(+(diff * 0.5f));
		// //totalReward += diff * 0.5f;
		// }
		// lastDistanceToTarget = distanceToTarget;
		//   // 1) Read current ArticulationBody linear velocity
		// Vector3 currentVel = robotRootArticulation.linearVelocity;

		// // 2) Compute change in velocity (jerk)
		// Vector3 deltaVel = currentVel - lastVelocityArt;
		// float jerk = deltaVel.magnitude;

		// // 3) Add a small negative reward to discourage abrupt changes
		// AddReward(-jerk * 0.01f);
		// totalReward+= - jerk * 0.01f;

		// lastVelocityArt = currentVel;

		// (Optional) small time penalty so agent finishes quickly
		
	}

	
	  void Update() {
		// Debug.Log("Update called");
		// Debug.Log("Last Distance to Target: " + lastDistanceToTarget);
		// Debug.Log("Current Distance to Target: " + Vector3.Distance(Robot.transform.position, targetSpeaker.transform.position));

		// If no clip is playing from speaker AudioSource
		if (!speakerAAudioSource.isPlaying) {
			// Assign a random clip and play it
			speakerAAudioSource.clip = (AudioClip)speakerAClips[Random.Range(0, speakerAClips.Length)];
			speakerAAudioSource.Play();
		}
		if (!speakerBAudioSource.isPlaying) {
			speakerBAudioSource.clip = (AudioClip)speakerBClips[Random.Range(0, speakerBClips.Length)];
			speakerBAudioSource.Play();
		}
		if (!speakerCAudioSource.isPlaying) {
			speakerCAudioSource.clip = (AudioClip)speakerCClips[Random.Range(0, speakerCClips.Length)];
			speakerCAudioSource.Play();
		}
    }

	private void RobotInput(float speed, float rotSpeed) // m/s and rad/s
        {
			// Ensure symmetric clamping for forward/backward and left/right
			speed = Mathf.Clamp(speed, -maxLinearSpeed, maxLinearSpeed);
			rotSpeed = Mathf.Clamp(rotSpeed, -maxRotationalSpeed, maxRotationalSpeed);
			// If robot's physical forward is opposite command convention, flip sign
			if (invertForward) {
				speed = -speed;
			}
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
            SetSpeed(wA1, wheel1Rotation);
            SetSpeed(wA2, wheel2Rotation);
        }
public override void Heuristic(in ActionBuffers actionsOut) {
	ActionSegment<int> discreteActionsOut = actionsOut.DiscreteActions;
	if(humanControl){
		// Forward/Backward
		if (Input.GetKey(KeyCode.W)) {
			discreteActionsOut[0] = 1; // Forward
		} else if (Input.GetKey(KeyCode.S)) {
			discreteActionsOut[0] = 2; // Backward
		} else {
			discreteActionsOut[0] = 0; // No movement
		}
		// Left/Right
		if (Input.GetKey(KeyCode.A)) {
			discreteActionsOut[1] = 2; // Left
		} else if (Input.GetKey(KeyCode.D)) {
			discreteActionsOut[1] = 1; // Right
		} else {
			discreteActionsOut[1] = 0; // No rotation
		}
	} else {
		discreteActionsOut[0] = Random.Range(0, 3); // Random action for speed
		discreteActionsOut[1] = Random.Range(0, 3); // Random action for rotation
	}
	// ActionSegment<float> continuousActionsOut = actionsOut.ContinuousActions;
	// 	if (humanControl) {
	// 		continuousActionsOut[0] = Input.GetAxis("Vertical");
	// 		continuousActionsOut[1] = -Input.GetAxis("Horizontal");
	// 	} else {
	// 		continuousActionsOut[0] = Random.Range(-1.0f, 1.0f);
	// 		continuousActionsOut[1] = Random.Range(-1.0f, 1.0f);
	// 	}
	}
private void SetSpeed(ArticulationBody joint, float wheelSpeed = float.NaN)
        {
            ArticulationDrive drive = joint.xDrive;
            
			drive.targetVelocity = wheelSpeed;
            
            joint.xDrive = drive;
        }
		
}