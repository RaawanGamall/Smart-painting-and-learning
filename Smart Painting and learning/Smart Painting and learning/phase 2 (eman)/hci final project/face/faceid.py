import face_recognition
import cv2
import numpy as np
import os
import socket

# ---------------- SOCKET ----------------
client = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
try:
    client.connect(("localhost", 3333))
    print("Connected to C# server")
except Exception as e:
    print("Socket connection failed:", e)
    client = None

# ---------------- LOAD KNOWN FACES ----------------
known_face_encodings = []
known_face_names = []
known_face_roles = []  # "student" or page message (young:F, old:M, ...)

BASE_DIR = os.path.dirname(os.path.abspath(__file__))

# category folder -> socket message -> C# page (TuioDemo.cs)
#   students      -> student:name  -> page1
#   female_young  -> young:F       -> page2youngF
#   male_young    -> young:M       -> page2youngM
#   female_old    -> old:F         -> page2OldF
#   male_old      -> old:M         -> page2OldM
CATEGORY_FOLDERS = {
    "students": "student",
    "female_young": "young:F",
    "male_young": "young:M",
    "female_old": "old:F",
    "male_old": "old:M",
}


def socket_message(role, name):
    if role == "student":
        return f"student:{name}"
    return role


def folder_has_photos(folder_path):
    for person_name in os.listdir(folder_path):
        person_dir = os.path.join(folder_path, person_name)
        if not os.path.isdir(person_dir):
            continue
        for f in os.listdir(person_dir):
            if f.lower().endswith((".jpg", ".jpeg", ".png")):
                return True
    return False


def load_faces_from_folder(folder_path, role):
    """Load every person subfolder that contains .jpg/.jpeg/.png face photos."""
    if not os.path.exists(folder_path):
        print(f"  Skip (missing): {folder_path}")
        return 0

    if not folder_has_photos(folder_path):
        print(f"  Skip (no photos): {os.path.basename(folder_path)}/")
        return 0

    loaded = 0
    for person_name in os.listdir(folder_path):
        person_dir = os.path.join(folder_path, person_name)

        if not os.path.isdir(person_dir):
            continue

        image_files = [
            os.path.join(person_dir, f)
            for f in os.listdir(person_dir)
            if f.lower().endswith((".jpg", ".jpeg", ".png"))
        ]

        for img_path in image_files:
            try:
                image = face_recognition.load_image_file(img_path)
                encodings = face_recognition.face_encodings(image)
                if encodings:
                    known_face_encodings.append(encodings[0])
                    known_face_names.append(person_name)
                    known_face_roles.append(role)
                    loaded += 1
                    print(f"  Loaded: {os.path.basename(folder_path)}/{person_name}  ->  {socket_message(role, person_name)}  <-  {img_path}")
                else:
                    print(f"  No face in: {img_path}")
            except Exception as e:
                print(f"  Error: {img_path}: {e}")

    return loaded


print("Scanning face folders...")
total = 0
for folder_name, role in CATEGORY_FOLDERS.items():
    folder_path = os.path.join(BASE_DIR, folder_name)
    print(f"[{folder_name}]")
    total += load_faces_from_folder(folder_path, role)

print(f"\nDone. {total} face encoding(s) from {len(known_face_names)} load(s).\n")
if total == 0:
    print("No faces loaded. Add photos under e.g. students/maram/photo.jpg")
    print("Then run TuioDemo (C#) first, then run this script again.\n")

# ---------------- CAMERA ----------------
cap = cv2.VideoCapture(0)
if not cap.isOpened():
    print("Camera not opened")
    exit()

face_locations = []
face_names = []
face_roles = []
process_this_frame = True

while True:
    ret, frame = cap.read()
    if not ret or frame is None:
        print("Failed to grab frame")
        break

    if process_this_frame:
        small_frame = cv2.resize(frame, (0, 0), fx=0.25, fy=0.25)
        rgb_small_frame = cv2.cvtColor(small_frame, cv2.COLOR_BGR2RGB)

        face_locations = face_recognition.face_locations(rgb_small_frame)
        face_encodings_frame = face_recognition.face_encodings(rgb_small_frame, face_locations)

        face_names = []
        face_roles = []

        for face_encoding in face_encodings_frame:
            name = "Unknown"
            role = "unknown"

            if known_face_encodings:
                matches = face_recognition.compare_faces(known_face_encodings, face_encoding)
                face_distances = face_recognition.face_distance(known_face_encodings, face_encoding)
                best_match_index = np.argmin(face_distances)

                if matches[best_match_index]:
                    name = known_face_names[best_match_index]
                    role = known_face_roles[best_match_index]

            face_names.append(name)
            face_roles.append(role)

    process_this_frame = not process_this_frame

    for (top, right, bottom, left), name, role in zip(face_locations, face_names, face_roles):
        top *= 4
        right *= 4
        bottom *= 4
        left *= 4

        if role == "student":
            color = (255, 100, 0)
        elif role != "unknown":
            color = (0, 200, 0)
        else:
            color = (0, 0, 255)

        cv2.rectangle(frame, (left, top), (right, bottom), color, 2)
        cv2.rectangle(frame, (left, bottom - 35), (right, bottom), color, cv2.FILLED)
        cv2.putText(frame, name, (left + 6, bottom - 6), cv2.FONT_HERSHEY_DUPLEX, 1.0, (255, 255, 255, 1))

    cv2.imshow("Face Login", frame)

    for name, role in zip(face_names, face_roles):
        if name != "Unknown" and role != "unknown" and client:
            msg = socket_message(role, name)
            try:
                client.send(msg.encode())
                print("Match -> open page:", msg)
            except Exception as e:
                print("Socket send error:", e)
            cap.release()
            cv2.destroyAllWindows()
            if client:
                client.close()
            exit()

    if cv2.waitKey(1) & 0xFF == 27:
        break

cap.release()
cv2.destroyAllWindows()
if client:
    client.close()
