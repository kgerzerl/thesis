# Reinforcement Learning-Based Robot Navigation in Simulated Environments

**Πλοήγηση Ρομπότ σε Περιβάλλοντα Προσομοίωσης με Χρήση Τεχνικών Ενισχυτικής Μάθησης**

Bachelor's thesis project by Konstantinos Gkezerlis, Department of Informatics, University of Piraeus (2026).
Supervisor: Prof. Aggelos Pikrakis.

**[Read the full thesis (PDF, in Greek)](thesis.pdf)**

## What this is

A simulated robot that finds a sound source **by hearing alone**. It has no camera, no LiDAR and no map.

The robot is placed in a furnished room in Unity with a speaker playing somewhere in it. It listens through a left and a right audio channel and learns, by trial and error, to drive to the speaker and get around the furniture. Steam Audio simulates how sound travels through the room, including how furniture blocks it and walls reflect it.

This kind of navigation is useful where cameras fail, such as in smoke or darkness, or when searching for people under rubble.

**Περίληψη:** Ένα ρομπότ σε προσομοίωση Unity μαθαίνει, με βαθιά ενισχυτική μάθηση (PPO + LSTM), να εντοπίζει μια πηγή ήχου και να πλοηγείται προς αυτήν παρακάμπτοντας έπιπλα, χρησιμοποιώντας μόνο στερεοφωνικό ήχο.

## How it works

```
speaker → Steam Audio → left/right audio → signal processing → PPO + LSTM → wheel commands
```

| Part | Details |
|---|---|
| Input | 2,048 values: 512 audio samples per channel, scaled to equal loudness, plus their FFT magnitudes on a log scale |
| Actions | Two choices per decision: stop / forward / backward, and straight / left / right |
| Network | 3 layers of 512 units, with LSTM memory (size 256, sequence length 128) |
| Algorithm | PPO, through Unity ML-Agents |

The memory lets the robot use what it heard earlier, for example when a sofa blocks the direct sound.

**Rewards**

| Event | Reward |
|---|---|
| Gets within 1 m of the speaker | +1 (episode ends) |
| Falls off the platform | −1 (episode ends) |
| Reaches 8,000 steps without finding it | −1 (episode ends) |
| Hits an obstacle | −0.006, where the collision script is attached |
| Every step | −0.0001 |

## Results

As reported in the thesis:

- The final agent reached the speaker in about 98% of episodes, in under 1,000 steps on average.
- The model using FFT input (`multiple_clip_39`) settled at a reward of about +0.58 to +0.61.
- The model using raw audio only (`multiple_clip_51`) stayed negative, between −0.43 and −0.81, even after 14.9 million steps.

The table above describes the current code, which may differ in places from the version described in the thesis.

## Setup

You need:

- **Unity 6000.2.13f1**
- **Git**, and about 1.5 GB of free space for the download, plus several more for Unity's cache
- **Python 3.10.12**, only if you want to train

The Steam Audio plugin is included. Unity downloads the other packages when you first open the project.

### 1. Get the project

```bash
git clone https://github.com/kgerzerl/thesis.git
```

In Unity Hub, choose **Add project from disk** and select the `thesis` folder. The first time you open it takes a while.

### 2. Import the furniture

These free packs can't be redistributed here, so import them yourself. Until you do, furniture will be missing from the scene.

- [Apartment Kit](https://assetstore.unity.com/packages/3d/props/apartment-kit-124055) by Brick Project Studio
- [Office Pack](https://nappin.itch.io/office-props-softpack) by Nappin

### 3. Add a voice

The voice recordings used in the thesis aren't licensed for redistribution. Use your own speech clips (`.wav`), or public-domain ones from [LibriVox](https://librivox.org). Put at least one in each folder:

```
Assets/Resources/Audio/SpeakerC/Train
Assets/Resources/Audio/SpeakerC/Test
```

The agent currently plays the first clip in the folder. Results may differ from the thesis with other recordings.

## Run the trained robot

1. Open `Assets/Scenes/New Scene 1.unity`. It already uses the trained `multiple_clip_39` model.
2. On the object with the **Simple Agent** component, check that **Is Training** is off.
3. Press **Play**.

It runs 100 episodes, prints the success rate, average reward and average steps in the Console, then stops.

## Train your own

```bash
python -m venv venv
source venv/bin/activate
pip install mlagents==1.1.0
mlagents-learn Assets/SimpleAgent.yaml --run-id=my_run
```

Turn **Is Training** on, then press **Play** in Unity when the terminal asks you to. To watch progress:

```bash
tensorboard --logdir results
```

The trained model is saved in `results/my_run`. To use it, copy its `.onnx` file into `Assets` and select it as **Model** in the agent's **Behavior Parameters**.

## Main files

| Path | Contents |
|---|---|
| `Assets/Scenes/New Scene 1.unity` | Main scene |
| `Assets/Scenes/New Scene.unity` | Earlier scene, without a trained model assigned |
| `Assets/script/SimpleAgent.cs` | The agent: audio processing, actions, rewards and evaluation |
| `Assets/script/col_sound.cs` | Collision sound and penalty |
| `Assets/SimpleAgent.yaml` | Training settings |
| `Assets/results/` | Trained models |

## Limitations

- Tested only in simulation, not on a real robot.
- The furniture doesn't move, and there is only one sound source.

## Credits

- [Unity ML-Agents](https://github.com/Unity-Technologies/ml-agents)
- [Steam Audio](https://valvesoftware.github.io/steam-audio/) by Valve
- [TurtleBot3](https://github.com/ROBOTIS-GIT/turtlebot3) by ROBOTIS, and the JetBot robot model
- Builds on P. Giannakopoulos, A. Pikrakis and Y. Cotronis, [A Deep Reinforcement Learning Approach to Audio-Based Navigation in a Multi-Speaker Environment](https://doi.org/10.1109/ICASSP39728.2021.9415013), ICASSP 2021
