import cv2
import numpy as np
import socket
import threading
import time

# ══════════════════════════════════════════════════════════════
#  LASER TRACKER — sends to port 4444 (same as MediaPipe paint)
#  Red laser by default. Change HSV range below for green laser.
#  Mouse simulation: LEFT CLICK + DRAG to simulate laser dot.
# ══════════════════════════════════════════════════════════════

CANVAS_W = 640
CANVAS_H = 480
PORT     = 4444

# ── RED laser HSV range (covers both red hue wraps 0-10 and 170-180) ──
RED_LOWER1 = np.array([0,   150, 150])
RED_UPPER1 = np.array([10,  255, 255])
RED_LOWER2 = np.array([170, 150, 150])
RED_UPPER2 = np.array([180, 255, 255])

# ── For GREEN laser, comment out red above and use: ──
# GREEN_LOWER = np.array([40, 150, 150])
# GREEN_UPPER = np.array([80, 255, 255])

# ══════════════════════════════════════════════════════════════
#  SOCKET SENDER
# ══════════════════════════════════════════════════════════════
def send_to(port, msg):
    def _send():
        try:
            s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            s.settimeout(0.1)
            s.connect(("localhost", port))
            s.send(msg.encode())
            s.close()
        except:
            pass
    threading.Thread(target=_send, daemon=True).start()

def send_point(x_norm, y_norm):
    px = int(x_norm * CANVAS_W)
    py = int(y_norm * CANVAS_H)
    send_to(PORT, f"{px},{py}")

def send_laser_click(x_norm, y_norm):
    px = int(x_norm * CANVAS_W)
    py = int(y_norm * CANVAS_H)
    send_to(PORT, f"LASER_CLICK|{px}|{py}")
    print(f"LASER CLICK at ({px},{py})")

def send_clear():
    send_to(PORT, "CLEAR")

# ══════════════════════════════════════════════════════════════
#  MOUSE SIMULATION (used when no real laser)
# ══════════════════════════════════════════════════════════════
mouse_x, mouse_y = -1, -1
mouse_down = False

def on_mouse(event, x, y, flags, param):
    global mouse_x, mouse_y, mouse_down
    if event == cv2.EVENT_LBUTTONDOWN:
        mouse_down = True
        send_to(PORT, "BREAK")
    elif event == cv2.EVENT_MOUSEMOVE and mouse_down:
        mouse_x, mouse_y = x, y
    elif event == cv2.EVENT_LBUTTONUP:
        mouse_down = False
        mouse_x, mouse_y = -1, -1
    elif event == cv2.EVENT_RBUTTONDOWN:
        send_clear()
        print("Cleared!")

# ══════════════════════════════════════════════════════════════
#  MAIN
# ══════════════════════════════════════════════════════════════
cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)
cap.set(cv2.CAP_PROP_FRAME_WIDTH,  640)
cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)

cv2.namedWindow("Laser Tracker")
cv2.setMouseCallback("Laser Tracker", on_mouse)

# Hover-click state
hover_start   = None
hover_x       = -1
hover_y       = -1
HOVER_SECONDS = 2.0      # hold laser still for 2s = click
HOVER_RADIUS  = 20       # pixels — how still counts as "still"
click_cooldown = 0

trail = []               # list of (x, y, timestamp) for fading trail
TRAIL_SECONDS = 1.5      # trail fades after this many seconds

last_dot = None          # last detected dot position for hover

USE_CAMERA = True        # set False to use mouse-only mode

print("=" * 50)
print("LASER TRACKER STARTED")
print("Camera mode: ON" if USE_CAMERA else "Mouse-only mode")
print("LEFT CLICK + DRAG = simulate laser")
print("RIGHT CLICK       = clear trail")
print("Q                 = quit")
print("=" * 50)

while True:
    ret, frame = cap.read()
    if not ret:
        # If camera fails, use blank frame for mouse-only testing
        frame = np.zeros((480, 640, 3), dtype=np.uint8)

    frame = cv2.flip(frame, 1)
    h, w = frame.shape[:2]
    now = time.time()

    dot_x, dot_y = -1, -1

    # ── 1. REAL LASER DETECTION ──
    if USE_CAMERA and ret:
        hsv  = cv2.cvtColor(frame, cv2.COLOR_BGR2HSV)
        mask1 = cv2.inRange(hsv, RED_LOWER1, RED_UPPER1)
        mask2 = cv2.inRange(hsv, RED_LOWER2, RED_UPPER2)
        mask  = cv2.bitwise_or(mask1, mask2)

        # Clean up noise
        kernel = np.ones((5, 5), np.uint8)
        mask   = cv2.erode(mask,  kernel, iterations=1)
        mask   = cv2.dilate(mask, kernel, iterations=2)

        contours, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL,
                                        cv2.CHAIN_APPROX_SIMPLE)
        if contours:
            biggest = max(contours, key=cv2.contourArea)
            area = cv2.contourArea(biggest)
            if area > 5:  # ignore tiny noise
                M = cv2.moments(biggest)
                if M["m00"] > 0:
                    dot_x = int(M["m10"] / M["m00"])
                    dot_y = int(M["m01"] / M["m00"])

    # ── 2. MOUSE SIMULATION fallback ──
    if dot_x == -1 and mouse_down and mouse_x >= 0:
        dot_x, dot_y = mouse_x, mouse_y

    # ── 3. PROCESS DOT POSITION ──
    if dot_x >= 0:
        norm_x = dot_x / w
        norm_y = dot_y / h

        # Send drawing point
        send_point(norm_x, norm_y)

        # Add to trail
        trail.append((dot_x, dot_y, now))

        # Hover-click detection
        if last_dot is not None:
            dist = np.sqrt((dot_x - last_dot[0])**2 + (dot_y - last_dot[1])**2)
            if dist < HOVER_RADIUS:
                if hover_start is None:
                    hover_start = now
                    hover_x, hover_y = dot_x, dot_y
                elif now - hover_start >= HOVER_SECONDS:
                    if now - click_cooldown > 3.0:  # 3s cooldown between clicks
                        click_cooldown = now
                        send_laser_click(norm_x, norm_y)
                        send_to(PORT, "BREAK")
                    hover_start = None
            else:
                hover_start = None
        last_dot = (dot_x, dot_y)
    else:
        last_dot    = None
        hover_start = None

    # ── 4. REMOVE OLD TRAIL POINTS ──
    trail = [(x, y, t) for (x, y, t) in trail if now - t < TRAIL_SECONDS]

    # ── 5. DRAW TRAIL ON FRAME ──
    for (x, y, t) in trail:
        age     = now - t
        alpha   = max(0.0, 1.0 - age / TRAIL_SECONDS)
        radius  = max(3, int(15 * alpha))
        # Golden star color: BGR (0, 215, 255)
        color   = (0, int(215 * alpha), int(255 * alpha))
        cv2.circle(frame, (x, y), radius, color, -1)
        # White core for glow effect
        cv2.circle(frame, (x, y), max(1, radius // 3), (255, 255, 255), -1)

    # ── 6. DRAW LIVE DOT ──
    if dot_x >= 0:
        cv2.circle(frame, (dot_x, dot_y), 18, (0, 0, 255), 3)   # red ring
        cv2.circle(frame, (dot_x, dot_y), 5,  (0, 215, 255), -1) # gold center

    # ── 7. HOVER PROGRESS RING ──
    if hover_start is not None and dot_x >= 0:
        progress = min(1.0, (now - hover_start) / HOVER_SECONDS)
        angle    = int(360 * progress)
        cv2.ellipse(frame, (hover_x, hover_y), (30, 30),
                    -90, 0, angle, (0, 255, 0), 3)
        cv2.putText(frame, "Hold...", (hover_x - 30, hover_y - 40),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0, 255, 0), 2)

    # ── 8. STATUS BAR ──
    status = "LASER DETECTED" if (USE_CAMERA and dot_x >= 0 and not mouse_down) else \
             "MOUSE SIMULATING" if mouse_down else "Waiting for laser..."
    color  = (0, 255, 0) if "DETECTED" in status else \
             (0, 215, 255) if "MOUSE" in status else (0, 0, 255)

    cv2.rectangle(frame, (0, 0), (w, 30), (0, 0, 0), -1)
    cv2.putText(frame, status, (10, 22),
                cv2.FONT_HERSHEY_SIMPLEX, 0.6, color, 2)
    cv2.putText(frame, "L-Click:Draw  R-Click:Clear  Q:Quit",
                (10, h - 10), cv2.FONT_HERSHEY_SIMPLEX, 0.4, (180, 180, 180), 1)

    cv2.imshow("Laser Tracker", frame)
    if cv2.waitKey(10) & 0xFF == ord("q"):
        break

cap.release()
cv2.destroyAllWindows()