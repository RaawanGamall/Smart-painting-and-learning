import cv2
import socket
from ultralytics import YOLO

# ── Config ──────────────────────────────────────────
PORT = 5555
HOST = "127.0.0.1"
CONFIDENCE = 0.5
# ────────────────────────────────────────────────────

# ── Labels your trained model outputs ──
# Run: print(fruits_model.names) to verify these match your .onnx class names
FRUITS     = {"apple", "banana", "watermelon", "orange", "mango", "grapes"}
VEGETABLES = {"carrot", "broccoli", "tomato", "corn"}

ANIMALS    = {"cow", "giraffe", "horse", "lion", "tiger"}

# ── Load models ──
fruits_model = YOLO("fruits_veggies_best.onnx", task="detect")   # ← your trained model
number_model = YOLO("best.onnx",               task="detect")
animal_model = YOLO("best_animals.onnx",       task="detect")

# Print class names so you can verify FRUITS/VEGETABLES sets above
print("[Fruits model classes]", fruits_model.names)
print("Models loaded!")


def send_to_csharp(message):
    try:
        s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        s.connect((HOST, PORT))
        s.send(message.encode("ascii"))
        s.close()
        print(f"[Sent] {message}")
    except Exception as e:
        print(f"[Socket Error] {e}")


def run():
    cap = cv2.VideoCapture(0)
    if not cap.isOpened():
        print("[Error] Cannot open camera")
        return

    cam_width  = int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))
    cam_height = int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))

    print(f"[YOLO] Running at {cam_width}x{cam_height} ...")
    print("Press Q to quit")

    last_sent = ""

    while True:
        ret, frame = cap.read()
        if not ret:
            break

        detected_msg = None

        # ── 1. Fruits & Vegetables (your trained model) ──
        fv_results = fruits_model.track(frame, verbose=False, persist=True)
        for result in fv_results:
            for box in result.boxes:
                conf = float(box.conf[0])
                if conf < CONFIDENCE:
                    continue
                label = fruits_model.names[int(box.cls[0])].lower()  # normalize to lowercase
                if label not in FRUITS and label not in VEGETABLES:
                    continue
                x1, y1, x2, y2 = map(int, box.xyxy[0])
                cx = (x1 + x2) // 2
                cy = (y1 + y2) // 2
                detected_msg = f"{label.upper()}|{cx}|{cy}"
                color = (0, 255, 0) if label in FRUITS else (255, 165, 0)
                cv2.rectangle(frame, (x1, y1), (x2, y2), color, 2)
                cv2.putText(frame, f"{label} {conf:.0%}", (x1, y1 - 8),
                            cv2.FONT_HERSHEY_SIMPLEX, 0.7, color, 2)

        # ── 2. Numbers (trained model) ──
        num_results = number_model.track(frame, verbose=False, persist=True)
        for result in num_results:
            for box in result.boxes:
                conf = float(box.conf[0])
                if conf < CONFIDENCE:
                    continue
                raw = int(number_model.names[int(box.cls[0])])
                label = str(min(raw + 1, 9))
                x1, y1, x2, y2 = map(int, box.xyxy[0])
                cx = (x1 + x2) // 2
                cy = (y1 + y2) // 2
                detected_msg = f"NUMBER_{label}|{cx}|{cy}"
                color = (0, 150, 255)
                cv2.rectangle(frame, (x1, y1), (x2, y2), color, 2)
                cv2.putText(frame, f"#{label} {conf:.0%}", (x1, y1 - 8),
                            cv2.FONT_HERSHEY_SIMPLEX, 0.7, color, 2)

        # ── 3. Animals (trained model) ──
        animal_results = animal_model.track(frame, verbose=False, persist=True)
        for result in animal_results:
            for box in result.boxes:
                conf = float(box.conf[0])
                if conf < CONFIDENCE:
                    continue
                label = animal_model.names[int(box.cls[0])]
                if label not in ANIMALS:
                    continue
                x1, y1, x2, y2 = map(int, box.xyxy[0])
                cx = (x1 + x2) // 2
                cy = (y1 + y2) // 2
                detected_msg = f"{label.upper()}|{cx}|{cy}"
                color = (255, 0, 200)
                cv2.rectangle(frame, (x1, y1), (x2, y2), color, 2)
                cv2.putText(frame, f"{label} {conf:.0%}", (x1, y1 - 8),
                            cv2.FONT_HERSHEY_SIMPLEX, 0.7, color, 2)

        # ── 4. Send to C# ──
        if detected_msg and detected_msg != last_sent:
            send_to_csharp(detected_msg)
            last_sent = detected_msg
        elif not detected_msg:
            last_sent = ""

        cv2.imshow("YOLO Tracker", frame)
        if cv2.waitKey(1) & 0xFF == ord('q'):
            break

    cap.release()
    cv2.destroyAllWindows()


if __name__ == "__main__":
    run()
