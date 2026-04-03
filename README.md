# Smart painting and learning
# 🎨 Smart Painting and Learning

An interactive **Human-Computer Interaction (HCI)** project that lets users draw in the air using hand gestures — and then **recognizes what they drew**. No mouse, stylus, or touch screen needed. Just your hand and a webcam.

Built with Python, OpenCV, and MediaPipe as part of an HCI course project.

---

## 📌 Table of Contents

- [About the Project](#about-the-project)
- [Features](#features)
- [Demo](#demo)
- [Tech Stack](#tech-stack)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Running the App](#running-the-app)
- [How It Works](#how-it-works)
- [Project Structure](#project-structure)
- [Team](#team)
- [License](#license)

---

## 📖 About the Project

**Smart Painting and Learning** is a gesture-based drawing application where users paint in the air using their index finger — tracked live via webcam. Once the user finishes drawing, the system **recognizes the drawn shape or object** and provides feedback.

This makes learning more engaging and hands-free, combining natural interaction with intelligent shape recognition in a single HCI experience. The system can recognize three shapes: **Circle**, **Triangle**, and **Square**.

---

## ✨ Features

- 🖐️ **Air Drawing** — Use your index finger as a brush; draw freely in the air without touching anything
- 🤖 **Shape Recognition** — After drawing, the system identifies whether the user drew a **Circle**, **Triangle**, or **Square**
- 🧹 **Erase Gesture** — Switch to eraser mode with a specific hand pose
- ✅ **Recognition Feedback** — Displays whether the system recognized a **Circle**, **Triangle**, or **Square**
- 🔵 **Bluetooth Connectivity** — Connects to external devices using their **MAC address** for wireless interaction and control

---

## 🎬 Demo

> *Add a GIF or screenshot of the app in action here*

```
📸 [ Insert demo screenshot or screen recording GIF ]
```

---

## 🛠️ Tech Stack

| Technology | Purpose |
|---|---|
| **Python 3.x** | Core programming language |
| **OpenCV** | Webcam capture, canvas rendering, image processing |
| **MediaPipe** | Real-time hand landmark detection & finger tracking |
| **NumPy** | Image array manipulation |
| **TensorFlow / CNN** *(if applicable)* | Drawing recognition model |
| **PyBluez / Bluetooth** | Device connectivity via MAC address |

> Update the table above to reflect the exact libraries used in your project.

---

## 🚀 Getting Started

### Prerequisites

- Python 3.7 or higher
- A working webcam
- pip (Python package manager)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/RaawanGamall/Smart-painting-and-learing.git
   cd Smart-painting-and-learing
   ```

2. **Install dependencies**
   ```bash
   pip install opencv-python mediapipe numpy
   ```

   Or if a `requirements.txt` exists:
   ```bash
   pip install -r requirements.txt
   ```

### Running the App

```bash
python main.py
```

> ⚠️ Make sure your webcam is connected before running. The app will open a window with your live camera feed.

---

## ⚙️ How It Works

```
Webcam Input
     │
     ▼
Hand Detection (MediaPipe)
     │  Detects 21 hand landmarks in real time
     ▼
Finger Tracking
     │  Index fingertip position tracked frame-by-frame
     ▼
Air Drawing Canvas (OpenCV)
     │  Stroke rendered as overlay on live video
     ▼
Drawing Recognition
     │  Captured drawing fed into recognition model
     ▼
Result Display
     └─ Shows recognized shape/object on screen
```

1. **Hand Detection** — MediaPipe detects 21 landmarks on the hand every frame.
2. **Fingertip Tracking** — The index fingertip (landmark #8) position is tracked across frames to form a stroke.
3. **Canvas Overlay** — Strokes are drawn onto a transparent layer and overlaid on the webcam feed using OpenCV.
4. **Gesture Modes** — Raising different fingers triggers different modes: draw, erase, clear, or confirm.
5. **Recognition** — When the user signals "done," the canvas is analyzed to classify the drawing as one of three shapes: **Circle**, **Triangle**, or **Square**, and the result is displayed on screen.

---

## 📁 Project Structure

```
Smart-painting-and-learing/
│
├── main.py                 # Entry point — launches the app
├── hand_detector.py        # MediaPipe hand tracking & gesture logic
├── canvas.py               # Drawing canvas and stroke management
├── recognizer.py           # Drawing recognition logic/model
├── colors.py               # Color palette definitions
├── utils.py                # Helper/utility functions
├── requirements.txt        # Python dependencies
└── README.md               # Project documentation
```

