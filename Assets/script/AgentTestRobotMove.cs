// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using Unity.MLAgents;
// using Unity.MLAgents.Sensors;
// using Unity.MLAgents.Actuators;

// public class AgentTestRobotMove : Agent
// {

//     [SerializeField] private ArticulationBody robotBody;
//     [SerializeField] private GAmeObject targetObject;
//     private Vector3 initialRobotPosition;
//     private Quaternion initialRobotRotation;
//     private Vector3 initialTargetPosition;  

//     public override void Initialize()
//     {
//         initialRobotPosition = robotBody.transform.position;
//         initialRobotRotation = robotBody.transform.rotation;
//         initialTargetPosition = targetObject.transform.position;
//     }
// }