from deepface import DeepFace
from imutils import face_utils
import imutils
import dlib
import cv2
import json
import time
import os

# -----------------------------
# FACE DETECTOR
# -----------------------------
face_detector = dlib.get_frontal_face_detector()

# -----------------------------
# LANDMARK MODEL
# -----------------------------
landmark_detector_68 = dlib.shape_predictor(
    "facial emtion/archive/shape_predictor_68_face_landmarks (2).dat"
)

# -----------------------------
# JSON PATH — always D:\ (read by KidEnglishPage.cs in Downloads project)
# -----------------------------
script_dir = os.path.dirname(os.path.abspath(__file__))
json_path = r"D:\year 4\HCI\hci final project\facial emtion\emotion.json"
os.makedirs(os.path.dirname(json_path), exist_ok=True)
print("Writing emotions to:", json_path)

# -----------------------------
# WRITE EMOTION FUNCTION
# -----------------------------
def write_emotion(emotion):
    folder = os.path.dirname(json_path)
    if folder:
        os.makedirs(folder, exist_ok=True)
    temp_path = json_path + ".tmp"
    with open(temp_path, "w") as f:
        json.dump({
            "emotion": emotion,
            "time": time.time()
        }, f)
    os.replace(temp_path, json_path)

# -----------------------------
# RESET TO NEUTRAL WHEN OPENED
# -----------------------------
write_emotion("neutral")

# -----------------------------
# WEBCAM
# -----------------------------
cam = cv2.VideoCapture(0, cv2.CAP_DSHOW)

if not cam.isOpened():
    write_emotion("neutral")
    print("Camera could not open")
    exit()

# -----------------------------
# VARIABLES
# -----------------------------
last_emotion = "neutral"
last_update = 0
emotion_start_time = time.time()
stable_emotion = "neutral"

# -----------------------------
# MAIN PROGRAM
# -----------------------------
try:

    while True:

        ret, frame = cam.read()

        if not ret:
            break

        frame = imutils.resize(frame, width=700)

        gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)

        faces = face_detector(gray)

        current_emotion = stable_emotion
        json_emotion = stable_emotion

        color = (0, 255, 255)

        # -----------------------------
        # FACE DETECTION
        # -----------------------------
        for face in faces:

            (x, y, w, h) = face_utils.rect_to_bb(face)

            roi = frame[y:y+h, x:x+w]

            try:

                analysis = DeepFace.analyze(
                    roi,
                    actions=['emotion'],
                    enforce_detection=False,
                    silent=True
                )

                detected_emotion = analysis[0]['dominant_emotion']

                # JSON uses detected emotion immediately (quiz reads this file)
                json_emotion = detected_emotion

                # -----------------------------
                # NATURAL STABILIZATION (display only)
                # -----------------------------
                if detected_emotion != last_emotion:

                    last_emotion = detected_emotion
                    emotion_start_time = time.time()

                else:

                    if time.time() - emotion_start_time > 0.5:
                        stable_emotion = detected_emotion

                current_emotion = detected_emotion

                # -----------------------------
                # COLORS
                # -----------------------------
                if current_emotion == "happy":
                    color = (0, 255, 0)

                elif current_emotion == "sad":
                    color = (255, 0, 0)

                elif current_emotion == "angry":
                    color = (0, 0, 255)

                elif current_emotion == "surprise":
                    color = (0, 255, 255)

                elif current_emotion == "fear":
                    color = (255, 0, 255)

                else:
                    color = (0, 255, 255)

            except Exception as e:

                current_emotion = stable_emotion
                color = (0, 255, 255)

            # -----------------------------
            # FACE BOX
            # -----------------------------
            cv2.rectangle(
                frame,
                (x, y),
                (x + w, y + h),
                color,
                2
            )

            # -----------------------------
            # EMOTION TEXT
            # -----------------------------
            cv2.putText(
                frame,
                current_emotion.upper(),
                (x, y - 10),
                cv2.FONT_HERSHEY_SIMPLEX,
                0.9,
                color,
                2
            )

        # -----------------------------
        # NO FACE DETECTED
        # -----------------------------
        if len(faces) == 0:

            stable_emotion = "neutral"
            last_emotion = "neutral"
            current_emotion = "neutral"
            json_emotion = "neutral"

        # -----------------------------
        # SAVE JSON EVERY 0.3 SEC
        # -----------------------------
        current_time = time.time()

        if current_time - last_update > 0.3:

            write_emotion(json_emotion)
            last_update = current_time

        # -----------------------------
        # SHOW WINDOW
        # -----------------------------
        cv2.imshow("Emotion AI", frame)

        # -----------------------------
        # ESC TO EXIT
        # -----------------------------
        if cv2.waitKey(1) == 27:
            break

finally:

    # -----------------------------
    # RESET TO NEUTRAL WHEN CLOSED
    # -----------------------------
    write_emotion("neutral")

    # -----------------------------
    # CLEANUP
    # -----------------------------
    cam.release()
    cv2.destroyAllWindows() 