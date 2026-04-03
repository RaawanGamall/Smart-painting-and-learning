import cv2
import mediapipe as mp
import mediapipe as mp
from mediapipe import solutions as mp_solutions
hands = mp_solutions.hands
drawing_utils = mp_solutions.drawing_utils

mp_hands = hands
mp_draw = drawing_utils

print("MediaPipe Hands loaded successfully")
import math
import socket
import threading
import time
import os
from dollarpy import Recognizer, Template, Point
import mediapipe as mp
import mediapipe as mp


mp_hands = hands
mp_holistic = holistic
mp_draw = drawing_utils


mp_hands    = mp.solutions.hands
mp_holistic = mp.solutions.holistic
mp_draw     = mp.solutions.drawing_utils

# ════════════════════════════════════════════════════════════════
#  GETPOINTS — ALL stroke_id=1 so DollarPy treats as one path
# ════════════════════════════════════════════════════════════════
def getPoints(videoURL, label):
    cap = cv2.VideoCapture(videoURL)
    points = []
    with mp_holistic.Holistic(min_detection_confidence=0.5,
                               min_tracking_confidence=0.5) as holistic:
        while cap.isOpened():
            ret, frame = cap.read()
            if not ret:
                break
            image = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            image.flags.writeable = False
            results = holistic.process(image)
            image.flags.writeable = True
            try:
                lm = results.pose_landmarks.landmark
                # ALL stroke_id=1 — one continuous path, no zero-length strokes
                points.append(Point(lm[11].x, lm[11].y, 1))  # L shoulder
                points.append(Point(lm[12].x, lm[12].y, 1))  # R shoulder
                points.append(Point(lm[13].x, lm[13].y, 1))  # L elbow
                points.append(Point(lm[14].x, lm[14].y, 1))  # R elbow
                points.append(Point(lm[15].x, lm[15].y, 1))  # L wrist
                points.append(Point(lm[16].x, lm[16].y, 1))  # R wrist
                points.append(Point(lm[23].x, lm[23].y, 1))  # L hip
                points.append(Point(lm[24].x, lm[24].y, 1))  # R hip
            except:
                pass
    cap.release()
    print("Loaded template:", label, "→", len(points), "points")
    return points

# ════════════════════════════════════════════════════════════════
#  SHAPE TEMPLATES
# ════════════════════════════════════════════════════════════════
def make_circle():
    pts = []
    for i in range(64):
        angle = (2 * math.pi * i) / 64
        pts.append(Point(0.5 + 0.3 * math.cos(angle),
                         0.5 + 0.3 * math.sin(angle), 1))
    return pts

def make_square_from(start_corner):
    steps = 30
    all_corners = [(0.1,0.1),(0.9,0.1),(0.9,0.9),(0.1,0.9)]
    corners = all_corners[start_corner:] + all_corners[:start_corner]
    pts = []
    for i in range(4):
        x1, y1 = corners[i]
        x2, y2 = corners[(i+1) % 4]
        for s in range(steps):
            t = s / steps
            pts.append(Point(x1 + t*(x2-x1), y1 + t*(y2-y1), 1))
    pts.append(Point(corners[0][0], corners[0][1], 1))
    return pts

def make_triangle_from(start_corner):
    steps = 30
    all_corners = [(0.5,0.1),(0.9,0.9),(0.1,0.9)]
    corners = all_corners[start_corner:] + all_corners[:start_corner]
    pts = []
    for i in range(3):
        x1, y1 = corners[i]
        x2, y2 = corners[(i+1) % 3]
        for s in range(steps):
            t = s / steps
            pts.append(Point(x1 + t*(x2-x1), y1 + t*(y2-y1), 1))
    pts.append(Point(corners[0][0], corners[0][1], 1))
    return pts

# ════════════════════════════════════════════════════════════════
#  BUILD RECOGNIZERS
# ════════════════════════════════════════════════════════════════
recognizer = Recognizer([
    Template("Circle",   make_circle()),
    Template("Square",   make_square_from(0)),
    Template("Square",   make_square_from(1)),
    Template("Square",   make_square_from(2)),
    Template("Square",   make_square_from(3)),
    Template("Triangle", make_triangle_from(0)),
    Template("Triangle", make_triangle_from(1)),
    Template("Triangle", make_triangle_from(2)),
])

swipe_enabled    = False
swipe_recognizer = None
SWIPE_MIN_PTS    = 40   # default, overridden below if videos exist

if os.path.exists("swipe_right.mp4") and os.path.exists("swipe_left.mp4"):
    swipe_right_pts  = getPoints("swipe_right.mp4", "Swipe Right")
    swipe_left_pts   = getPoints("swipe_left.mp4",  "Swipe Left")
    swipe_recognizer = Recognizer([
        Template("Swipe Right", swipe_right_pts),
        Template("Swipe Left",  swipe_left_pts),
    ])
    # Match live collection size to template size
    SWIPE_MIN_PTS = min(len(swipe_right_pts), len(swipe_left_pts)) // 4
    print(f"Will collect {SWIPE_MIN_PTS} points per swipe attempt")
    print(f"Will collect {SWIPE_MIN_PTS} points per swipe attempt")
    swipe_enabled = True
    print("✅ Swipe detection ENABLED")
else:
    print("⚠️  No swipe videos found — swipe detection disabled")

# ════════════════════════════════════════════════════════════════
#  RESAMPLE PATH
# ════════════════════════════════════════════════════════════════
def resample_path(pts, n=128):
    if len(pts) < 2:
        return pts
    distances = [0.0]
    for i in range(1, len(pts)):
        if pts[i].stroke_id != pts[i-1].stroke_id:
            distances.append(distances[-1])
            continue
        dx = pts[i].x - pts[i-1].x
        dy = pts[i].y - pts[i-1].y
        distances.append(distances[-1] + math.sqrt(dx*dx + dy*dy))
    total_length = distances[-1]
    if total_length == 0:
        return pts
    resampled = []
    for j in range(n):
        target_dist = (j / (n-1)) * total_length
        for k in range(1, len(distances)):
            if distances[k] >= target_dist:
                seg_len = distances[k] - distances[k-1]
                t = 0.0 if seg_len == 0 else (target_dist - distances[k-1]) / seg_len
                nx = pts[k-1].x + t * (pts[k].x - pts[k-1].x)
                ny = pts[k-1].y + t * (pts[k].y - pts[k-1].y)
                resampled.append(Point(nx, ny, 1))
                break
    return resampled

# ════════════════════════════════════════════════════════════════
#  SOCKETS
# ════════════════════════════════════════════════════════════════
def send_to(port, msg):
    def _send():
        try:
            soc = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            soc.settimeout(0.1)
            soc.connect(("localhost", port))
            soc.send(msg.encode())
            soc.close()
        except:
            pass
    threading.Thread(target=_send, daemon=True).start()

def send_draw(msg):
    send_to(4444, msg)
    send_to(4445, msg)

def send_point(x_norm, y_norm, canvas_w=640, canvas_h=480):
    px = int(x_norm * canvas_w)
    py = int(y_norm * canvas_h)
    send_draw(str(px) + "," + str(py))

def send_result(shape_name):
    send_to(3333, "SHAPE_" + shape_name.upper())
    send_to(4444, "SHAPE_" + shape_name.upper())
    print("Recognized:", shape_name)

# ════════════════════════════════════════════════════════════════
#  FINGER DETECTION
# ════════════════════════════════════════════════════════════════
def fingers_up(hand_landmarks):
    tips = [8, 12, 16, 20]
    pips = [6, 10, 14, 18]
    up = []
    for tip, pip in zip(tips, pips):
        up.append(hand_landmarks.landmark[tip].y <
                  hand_landmarks.landmark[pip].y)
    return up

# ════════════════════════════════════════════════════════════════
#  SMOOTHING
# ════════════════════════════════════════════════════════════════
smooth_buffer = []
SMOOTH_N = 5

def smooth_point(x, y):
    smooth_buffer.append((x, y))
    if len(smooth_buffer) > SMOOTH_N:
        smooth_buffer.pop(0)
    avg_x = sum(p[0] for p in smooth_buffer) / len(smooth_buffer)
    avg_y = sum(p[1] for p in smooth_buffer) / len(smooth_buffer)
    return avg_x, avg_y

# ════════════════════════════════════════════════════════════════
#  CAMERA + STATE
# ════════════════════════════════════════════════════════════════
cap = cv2.VideoCapture(1, cv2.CAP_DSHOW)

path              = []
stroke            = 1
drawing           = False
finger_was_up     = False
result_text       = ""
result_timer      = 0
palm_counter      = 0
peace_counter     = 0
not_index_counter = 0
swipe_body_pts    = []
swipe_cooldown    = 0
HOLD_FRAMES       = 20
DEBOUNCE_FRAMES   = 4

# ════════════════════════════════════════════════════════════════
#  MAIN LOOP
# ════════════════════════════════════════════════════════════════
with mp_hands.Hands(min_detection_confidence=0.7,
                    min_tracking_confidence=0.7) as hands, \
     mp_holistic.Holistic(min_detection_confidence=0.5,
                          min_tracking_confidence=0.5) as holistic:

    while cap.isOpened():
        ret, frame = cap.read()
        if not ret:
            break

        image = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        image = cv2.flip(image, 1)
        image.flags.writeable = False
        results          = hands.process(image)
        holistic_results = holistic.process(image)
        image.flags.writeable = True
        image = cv2.cvtColor(image, cv2.COLOR_RGB2BGR)

        h, w, _ = image.shape
        finger_up_now = False
        current_time  = time.time()
        is_fist_now   = False

        # ── Collect pose points this frame (always outside try/except) ──
        pose_this_frame = []
        if swipe_enabled:
            try:
                lm_pose = holistic_results.pose_landmarks.landmark
                # ALL stroke_id=1 — matches how templates were built
                pose_this_frame = [
                    Point(lm_pose[11].x, lm_pose[11].y, 1),
                    Point(lm_pose[12].x, lm_pose[12].y, 1),
                    Point(lm_pose[13].x, lm_pose[13].y, 1),
                    Point(lm_pose[14].x, lm_pose[14].y, 1),
                    Point(lm_pose[15].x, lm_pose[15].y, 1),
                    Point(lm_pose[16].x, lm_pose[16].y, 1),
                    Point(lm_pose[23].x, lm_pose[23].y, 1),
                    Point(lm_pose[24].x, lm_pose[24].y, 1),
                ]
            except:
                pass

        # ── Hand gesture detection ──
        if results.multi_hand_landmarks:
            for hand_landmarks in results.multi_hand_landmarks:
                mp_draw.draw_landmarks(image, hand_landmarks,
                                       mp_hands.HAND_CONNECTIONS)
            try:
                hand      = results.multi_hand_landmarks[0]
                up        = fingers_up(hand)
                index_up  = up[0]
                middle_up = up[1]
                ring_up   = up[2]
                pinky_up  = up[3]

                lm    = hand.landmark[8]
                sx, sy = smooth_point(lm.x, lm.y)
                cx = int(sx * w)
                cy = int(sy * h)

                is_index = (index_up and not middle_up and not ring_up and not pinky_up)
                is_peace = (index_up and middle_up and not ring_up and not pinky_up)
                is_palm  = (index_up and middle_up and ring_up and pinky_up)
                is_fist  = (not index_up and not middle_up and not ring_up and not pinky_up)

                # ☝️ INDEX → DRAW
                if is_index:
                    palm_counter = 0; peace_counter = 0
                    not_index_counter = 0; finger_up_now = True
                    swipe_body_pts = []
                    cv2.circle(image, (cx, cy), 10, (0, 255, 0), -1)
                    if not drawing:
                        drawing = True
                        print("Drawing!")
                    if not finger_was_up:
                        stroke += 1
                        send_draw("BREAK")
                    path.append(Point(sx, sy, stroke))
                    send_point(sx, sy)

                # ✌️ PEACE → RECOGNIZE SHAPE
                elif is_peace:
                    palm_counter = 0; not_index_counter = 0
                    peace_counter += 1; drawing = False
                    swipe_body_pts = []
                    cv2.circle(image, (cx, cy), 10, (255, 0, 255), -1)
                    if peace_counter >= HOLD_FRAMES:
                        peace_counter = 0
                        if len(path) > 10:
                            resampled  = resample_path(path, n=128)
                            result     = recognizer.recognize(resampled)
                            shape_name = result[0]
                            score      = result[1]
                            print("Score:", round(score, 3), " Shape:", shape_name)
                            if score > 0.2:
                                result_text = "Shape: " + shape_name + " (" + str(round(score, 2)) + ")"
                                send_result(shape_name)
                            else:
                                result_text = "Not confident! Close your shape."
                        else:
                            result_text = "Draw something first!"
                        result_timer = current_time

                # 🖐️ PALM → CLEAR
                elif is_palm:
                    peace_counter = 0; not_index_counter = 0
                    palm_counter += 1; drawing = False
                    swipe_body_pts = []
                    cv2.circle(image, (cx, cy), 10, (0, 165, 255), -1)
                    if palm_counter >= HOLD_FRAMES:
                        palm_counter = 0
                        path = []; stroke = 1
                        smooth_buffer.clear()
                        send_draw("CLEAR")
                        result_text  = "Cleared!"
                        result_timer = current_time
                        print("Cleared!")

                # ✊ FIST → SWIPE MODE
                elif is_fist:
                    not_index_counter += 1
                    peace_counter = 0; palm_counter = 0
                    is_fist_now = True
                    if not_index_counter >= DEBOUNCE_FRAMES:
                        drawing = False
                    cv2.circle(image, (cx, cy), 10, (0, 0, 255), -1)

                # OTHER
                else:
                    not_index_counter += 1
                    palm_counter = 0; peace_counter = 0
                    swipe_body_pts = []
                    if not_index_counter >= DEBOUNCE_FRAMES:
                        drawing = False
                    cv2.circle(image, (cx, cy), 10, (255, 255, 0), -1)

            except Exception as e:
                print("Gesture error:", e)

        # ════════════════════════════════════════════════════════
        #  SWIPE DETECTION — outside try/except, always safe
        # ════════════════════════════════════════════════════════
        if swipe_enabled:
            if is_fist_now:
                swipe_body_pts.extend(pose_this_frame)
                print(f"Collecting swipe... {len(swipe_body_pts)}/{SWIPE_MIN_PTS} pts", end="\r")

                if len(swipe_body_pts) >= SWIPE_MIN_PTS:
                    # Check wrist actually moved before recognizing
                    wrist_pts = [p for p in swipe_body_pts
                                 if 0.4 < p.y < 0.9]  # wrists are mid-screen vertically
                    xs = [p.x for p in swipe_body_pts]
                    x_range = max(xs) - min(xs)

                    if x_range < 0.1:
                        print(f"\nNot enough movement ({round(x_range,2)}) — swipe wider!")
                    else:
                        try:
                            result     = swipe_recognizer.recognize(swipe_body_pts)
                            shape_name = result[0]
                            score      = result[1]
                            print(f"\nSwipe score: {round(score,3)}  →  {shape_name}")
                            if score > 0.2 and shape_name != "None" and current_time - swipe_cooldown > 3.5:
                                swipe_cooldown = current_time
                                result_text    = shape_name + " !"
                                result_timer   = current_time
                                send_to(4444, shape_name.upper().replace(" ", "_"))
                                print("✅ SENT:", shape_name)
                        except Exception as e:
                            print(f"\nSwipe error: {e}")

                    swipe_body_pts = []
            else:
                swipe_body_pts = []

        finger_was_up = finger_up_now

        # ── Blue drawing trail ──
        if len(path) > 1:
            for i in range(1, len(path)):
                if path[i].stroke_id == path[i-1].stroke_id:
                    x1 = int(path[i-1].x * w); y1 = int(path[i-1].y * h)
                    x2 = int(path[i].x * w);   y2 = int(path[i].y * h)
                    cv2.line(image, (x1,y1), (x2,y2), (255,0,0), 3)

        # ── Status bar ──
        if drawing:
            cv2.putText(image, "DRAWING",
                        (10,30), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0,255,0), 2)
        else:
            cv2.putText(image, "Index=Draw  Peace=Recognize  Palm=Clear  Fist=Swipe",
                        (10,30), cv2.FONT_HERSHEY_SIMPLEX, 0.4, (0,0,255), 2)

        # ── Result text 3 seconds ──
        if result_text and current_time - result_timer < 3:
            cv2.putText(image, result_text, (10,70),
                        cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0,255,255), 2)
            if "Swipe Right" in result_text:
                cv2.putText(image, ">>>>>>>", (w//2-100, h//2),
                            cv2.FONT_HERSHEY_SIMPLEX, 2, (0,255,255), 4)
            elif "Swipe Left" in result_text:
                cv2.putText(image, "<<<<<<<", (w//2-100, h//2),
                            cv2.FONT_HERSHEY_SIMPLEX, 2, (0,255,255), 4)

        # ── Peace progress bar ──
        if 0 < peace_counter < HOLD_FRAMES:
            bw = int((peace_counter / HOLD_FRAMES) * 200)
            cv2.rectangle(image, (10,h-40), (210,h-20), (80,80,80), -1)
            cv2.rectangle(image, (10,h-40), (10+bw,h-20), (255,0,255), -1)
            cv2.putText(image, "Hold peace to recognize...",
                        (10,h-45), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255,0,255), 1)

        # ── Palm progress bar ──
        if 0 < palm_counter < HOLD_FRAMES:
            bw = int((palm_counter / HOLD_FRAMES) * 200)
            cv2.rectangle(image, (10,h-40), (210,h-20), (80,80,80), -1)
            cv2.rectangle(image, (10,h-40), (10+bw,h-20), (0,165,255), -1)
            cv2.putText(image, "Hold palm to clear...",
                        (10,h-45), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0,165,255), 1)

        # ── Swipe progress bar ──
        if swipe_enabled and len(swipe_body_pts) > 0:
            bw = min(int((len(swipe_body_pts) / SWIPE_MIN_PTS) * 200), 200)
            cv2.rectangle(image, (10,h-70), (210,h-50), (80,80,80), -1)
            cv2.rectangle(image, (10,h-70), (10+bw,h-50), (0,0,255), -1)
            cv2.putText(image, "Swipe now...",
                        (10,h-75), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0,0,255), 1)

        cv2.imshow("Smart Drawing", image)
        if cv2.waitKey(10) & 0xFF == ord("q"):
            break

cap.release()
cv2.destroyAllWindows()