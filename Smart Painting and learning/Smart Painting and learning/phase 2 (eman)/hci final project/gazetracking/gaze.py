import math
import socket
import time
from pathlib import Path

import cv2
import dlib
import numpy as np


# ─────────────────────────────────────────────
# Pupil
# ─────────────────────────────────────────────

class Pupil:

    def __init__(self, eye_frame, threshold):
        self.iris_frame = None
        self.threshold = threshold
        self.x = None
        self.y = None

        self.detect_iris(eye_frame)

    @staticmethod
    def image_processing(eye_frame, threshold):

        kernel = np.ones((3, 3), np.uint8)

        new_frame = cv2.bilateralFilter(
            eye_frame,
            10,
            15,
            15
        )

        new_frame = cv2.erode(
            new_frame,
            kernel,
            iterations=3
        )

        new_frame = cv2.threshold(
            new_frame,
            threshold,
            255,
            cv2.THRESH_BINARY
        )[1]

        return new_frame

    def detect_iris(self, eye_frame):

        self.iris_frame = self.image_processing(
            eye_frame,
            self.threshold
        )

        contours, _ = cv2.findContours(
            self.iris_frame,
            cv2.RETR_TREE,
            cv2.CHAIN_APPROX_NONE
        )[-2:]

        contours = sorted(
            contours,
            key=cv2.contourArea
        )

        try:
            moments = cv2.moments(contours[-2])

            self.x = int(
                moments['m10'] / moments['m00']
            )

            self.y = int(
                moments['m01'] / moments['m00']
            )

        except (IndexError, ZeroDivisionError):
            pass


# ─────────────────────────────────────────────
# Calibration
# ─────────────────────────────────────────────

class Calibration:

    def __init__(self):

        self.nb_frames = 20

        self.thresholds_left = []
        self.thresholds_right = []

    def is_complete(self):

        return (
            len(self.thresholds_left) >= self.nb_frames
            and
            len(self.thresholds_right) >= self.nb_frames
        )

    def threshold(self, side):

        if side == 0:

            return int(
                sum(self.thresholds_left)
                /
                len(self.thresholds_left)
            )

        elif side == 1:

            return int(
                sum(self.thresholds_right)
                /
                len(self.thresholds_right)
            )

    @staticmethod
    def iris_size(frame):

        frame = frame[5:-5, 5:-5]

        height, width = frame.shape[:2]

        nb_pixels = height * width

        nb_blacks = (
            nb_pixels -
            cv2.countNonZero(frame)
        )

        return nb_blacks / nb_pixels

    @staticmethod
    def find_best_threshold(eye_frame):

        average_iris_size = 0.48

        trials = {}

        for threshold in range(5, 100, 5):

            iris_frame = Pupil.image_processing(
                eye_frame,
                threshold
            )

            trials[threshold] = Calibration.iris_size(
                iris_frame
            )

        best_threshold, iris_size = min(
            trials.items(),
            key=(
                lambda p:
                abs(p[1] - average_iris_size)
            )
        )

        return best_threshold

    def evaluate(self, eye_frame, side):

        threshold = self.find_best_threshold(
            eye_frame
        )

        if side == 0:
            self.thresholds_left.append(threshold)

        elif side == 1:
            self.thresholds_right.append(threshold)


# ─────────────────────────────────────────────
# Eye
# ─────────────────────────────────────────────

class Eye:

    LEFT_EYE_POINTS = [36, 37, 38, 39, 40, 41]

    RIGHT_EYE_POINTS = [42, 43, 44, 45, 46, 47]

    def __init__(
        self,
        original_frame,
        landmarks,
        side,
        calibration
    ):

        self.frame = None
        self.origin = None
        self.center = None
        self.pupil = None
        self.landmark_points = None

        self._analyze(
            original_frame,
            landmarks,
            side,
            calibration
        )

    @staticmethod
    def _middle_point(p1, p2):

        x = int((p1.x + p2.x) / 2)

        y = int((p1.y + p2.y) / 2)

        return (x, y)

    def _isolate(self, frame, landmarks, points):

        region = np.array(
            [
                (
                    landmarks.part(point).x,
                    landmarks.part(point).y
                )
                for point in points
            ]
        )

        region = region.astype(np.int32)

        self.landmark_points = region

        height, width = frame.shape[:2]

        black_frame = np.zeros(
            (height, width),
            np.uint8
        )

        mask = np.full(
            (height, width),
            255,
            np.uint8
        )

        cv2.fillPoly(
            mask,
            [region],
            (0, 0, 0)
        )

        eye = cv2.bitwise_not(
            black_frame,
            frame.copy(),
            mask=mask
        )

        margin = 5

        min_x = np.min(region[:, 0]) - margin
        max_x = np.max(region[:, 0]) + margin

        min_y = np.min(region[:, 1]) - margin
        max_y = np.max(region[:, 1]) + margin

        self.frame = eye[
            min_y:max_y,
            min_x:max_x
        ]

        self.origin = (min_x, min_y)

        height, width = self.frame.shape[:2]

        self.center = (
            width / 2,
            height / 2
        )

    def _blinking_ratio(
        self,
        landmarks,
        points
    ):

        left = (
            landmarks.part(points[0]).x,
            landmarks.part(points[0]).y
        )

        right = (
            landmarks.part(points[3]).x,
            landmarks.part(points[3]).y
        )

        top = self._middle_point(
            landmarks.part(points[1]),
            landmarks.part(points[2])
        )

        bottom = self._middle_point(
            landmarks.part(points[5]),
            landmarks.part(points[4])
        )

        eye_width = math.hypot(
            (left[0] - right[0]),
            (left[1] - right[1])
        )

        eye_height = math.hypot(
            (top[0] - bottom[0]),
            (top[1] - bottom[1])
        )

        try:
            ratio = eye_width / eye_height

        except ZeroDivisionError:
            ratio = None

        return ratio

    def _analyze(
        self,
        original_frame,
        landmarks,
        side,
        calibration
    ):

        if side == 0:
            points = self.LEFT_EYE_POINTS

        elif side == 1:
            points = self.RIGHT_EYE_POINTS

        else:
            return

        self.blinking = self._blinking_ratio(
            landmarks,
            points
        )

        self._isolate(
            original_frame,
            landmarks,
            points
        )

        if not calibration.is_complete():

            calibration.evaluate(
                self.frame,
                side
            )

        threshold = calibration.threshold(side)

        self.pupil = Pupil(
            self.frame,
            threshold
        )


# ─────────────────────────────────────────────
# GazeTracking
# ─────────────────────────────────────────────

class GazeTracking:

    def __init__(self):

        self.frame = None

        self.eye_left = None
        self.eye_right = None

        self.calibration = Calibration()

        self._face_detector = (
            dlib.get_frontal_face_detector()
        )

        model_path = (
            Path(__file__).parent
            / "trained_models"
            / "shape_predictor_68_face_landmarks.dat"
        )

        self._predictor = dlib.shape_predictor(
            str(model_path)
        )

    @property
    def pupils_located(self):

        try:

            int(self.eye_left.pupil.x)
            int(self.eye_left.pupil.y)

            int(self.eye_right.pupil.x)
            int(self.eye_right.pupil.y)

            return True

        except (AttributeError, TypeError):

            return False

    def _analyze(self):

        frame = cv2.cvtColor(
            self.frame,
            cv2.COLOR_BGR2GRAY
        )

        faces = self._face_detector(frame)

        try:

            landmarks = self._predictor(
                frame,
                faces[0]
            )

            self.eye_left = Eye(
                frame,
                landmarks,
                0,
                self.calibration
            )

            self.eye_right = Eye(
                frame,
                landmarks,
                1,
                self.calibration
            )

        except IndexError:

            self.eye_left = None
            self.eye_right = None

    def refresh(self, frame):

        self.frame = frame

        self._analyze()

    def pupil_left_coords(self):

        if self.pupils_located:

            x = (
                self.eye_left.origin[0]
                +
                self.eye_left.pupil.x
            )

            y = (
                self.eye_left.origin[1]
                +
                self.eye_left.pupil.y
            )

            return (x, y)

    def pupil_right_coords(self):

        if self.pupils_located:

            x = (
                self.eye_right.origin[0]
                +
                self.eye_right.pupil.x
            )

            y = (
                self.eye_right.origin[1]
                +
                self.eye_right.pupil.y
            )

            return (x, y)

    def horizontal_ratio(self):

        if self.pupils_located:

            pupil_left = (
                self.eye_left.pupil.x
                /
                (self.eye_left.center[0] * 2 - 10)
            )

            pupil_right = (
                self.eye_right.pupil.x
                /
                (self.eye_right.center[0] * 2 - 10)
            )

            return (
                pupil_left +
                pupil_right
            ) / 2

    def is_right(self):

        if self.pupils_located:

            return (
                self.horizontal_ratio()
                <= 0.40
            )

    def is_left(self):

        if self.pupils_located:

            return (
                self.horizontal_ratio()
                >= 0.60
            )

    def is_center(self):

        if self.pupils_located:

            return (
                self.is_right() is not True
                and
                self.is_left() is not True
            )

    def is_blinking(self):

        if self.pupils_located:

            blinking_ratio = (
                self.eye_left.blinking
                +
                self.eye_right.blinking
            ) / 2

            return blinking_ratio > 3.8

    def annotated_frame(self):

        frame = self.frame.copy()

        if self.pupils_located:

            color = (0, 255, 0)

            x_left, y_left = (
                self.pupil_left_coords()
            )

            x_right, y_right = (
                self.pupil_right_coords()
            )

            cv2.line(
                frame,
                (x_left - 5, y_left),
                (x_left + 5, y_left),
                color
            )

            cv2.line(
                frame,
                (x_left, y_left - 5),
                (x_left, y_left + 5),
                color
            )

            cv2.line(
                frame,
                (x_right - 5, y_right),
                (x_right + 5, y_right),
                color
            )

            cv2.line(
                frame,
                (x_right, y_right - 5),
                (x_right, y_right + 5),
                color
            )

        return frame

    def gaze_point(self):
        """Average pupil position on the current frame (gaze proxy)."""

        if not self.pupils_located or self.is_blinking():
            return None

        left = self.pupil_left_coords()
        right = self.pupil_right_coords()

        return (
            int((left[0] + right[0]) / 2),
            int((left[1] + right[1]) / 2),
        )

    def screen_coords(self, screen_w=640, screen_h=480):
        """Map gaze to app screen coordinates (matches page1.cs size)."""

        if not self.pupils_located or self.is_blinking():
            return None

        ratio = self.horizontal_ratio()
        if ratio is None:
            return None

        left = self.pupil_left_coords()
        right = self.pupil_right_coords()
        frame_h, _frame_w = self.frame.shape[:2]
        avg_y = (left[1] + right[1]) / 2

        x = int(ratio * screen_w)
        y = int((avg_y / frame_h) * screen_h)

        x = max(0, min(screen_w - 1, x))
        y = max(0, min(screen_h - 1, y))

        return x, y


# ─────────────────────────────────────────────
# Gaze heatmap
# ─────────────────────────────────────────────

class GazeHeatmap:

    def __init__(self, width, height, radius=12, blur_size=41):
        self.width = width
        self.height = height
        self.radius = radius
        self.blur_size = blur_size if blur_size % 2 == 1 else blur_size + 1
        self.accum = np.zeros((height, width), dtype=np.float32)
        self.point_count = 0

    def _ensure_size(self, width, height):
        if width == self.width and height == self.height:
            return

        self.width = width
        self.height = height
        self.accum = np.zeros((height, width), dtype=np.float32)
        self.point_count = 0

    def add_point(self, x, y, weight=1.0):
        x = int(x)
        y = int(y)

        if not (0 <= x < self.width and 0 <= y < self.height):
            return

        cv2.circle(
            self.accum,
            (x, y),
            self.radius,
            float(weight),
            -1,
        )
        self.point_count += 1

    def reset(self):
        self.accum.fill(0)
        self.point_count = 0

    def overlay(self, frame, alpha=0.45):
        if self.point_count == 0 or self.accum.max() <= 0:
            return frame

        normalized = self.accum / self.accum.max()
        blurred = cv2.GaussianBlur(
            normalized,
            (self.blur_size, self.blur_size),
            0,
        )

        heat_uint8 = (blurred * 255).astype(np.uint8)
        colored = cv2.applyColorMap(heat_uint8, cv2.COLORMAP_JET)

        return cv2.addWeighted(frame, 1 - alpha, colored, alpha, 0)

    def save(self, path):
        if self.point_count == 0 or self.accum.max() <= 0:
            return False

        normalized = self.accum / self.accum.max()
        blurred = cv2.GaussianBlur(
            normalized,
            (self.blur_size, self.blur_size),
            0,
        )

        heat_uint8 = (blurred * 255).astype(np.uint8)
        colored = cv2.applyColorMap(heat_uint8, cv2.COLORMAP_JET)

        cv2.imwrite(str(path), colored)
        return True


# ─────────────────────────────────────────────
# MAIN
# ─────────────────────────────────────────────

if __name__ == "__main__":

    gaze = GazeTracking()

    cap = cv2.VideoCapture(0)

    center_start = None

    popup_sent = False

    heatmap = None
    show_heatmap = False
    heatmap_dir = Path(__file__).parent / "heatmaps"
    heatmap_dir.mkdir(exist_ok=True)

    SCREEN_W = 640
    SCREEN_H = 480


    last_gaze_send = 0.0

    def send_message(msg):

        try:

            client = socket.socket(
                socket.AF_INET,
                socket.SOCK_STREAM
            )

            client.settimeout(1.0)
            client.connect(
                ("localhost", 4444)
            )

            client.send(msg.encode())

            client.close()

            return True

        except Exception as ex:
            print(f"[gaze] send failed ({msg}): {ex}")
            return False


    while True:

        _, frame = cap.read()

        gaze.refresh(frame)

        h, w = frame.shape[:2]

        if heatmap is None:
            heatmap = GazeHeatmap(w, h)
        else:
            heatmap._ensure_size(w, h)

        gaze_pt = gaze.gaze_point()
        screen_pt = gaze.screen_coords(SCREEN_W, SCREEN_H)

        if gaze_pt is not None:
            heatmap.add_point(gaze_pt[0], gaze_pt[1])

        now = time.time()
        if screen_pt is not None and (now - last_gaze_send) >= 0.1:
            send_message(f"GAZE,{screen_pt[0]},{screen_pt[1]}")
            last_gaze_send = now

        annotated = gaze.annotated_frame()

        if show_heatmap:
            annotated = heatmap.overlay(annotated)

        text = ""

        if gaze.is_blinking():

            text = "Blinking"

            center_start = None
            popup_sent = False

        elif gaze.is_right():

            text = "Looking right"

            center_start = None
            popup_sent = False

        elif gaze.is_left():

            text = "Looking left"

            center_start = None
            popup_sent = False

        elif gaze.is_center():

            text = "Looking center"

            if center_start is None:

                center_start = time.time()

            elapsed = (
                time.time()
                -
                center_start
            )

            cv2.putText(
                annotated,
                f"Center Time: {int(elapsed)}",
                (90, 220),
                cv2.FONT_HERSHEY_DUPLEX,
                1,
                (0, 255, 0),
                2
            )

            # after 5 sec — retry so CENTER is not lost behind GAZE messages
            if elapsed >= 5 and not popup_sent:
                for attempt in range(8):
                    if send_message("CENTER,True"):
                        print("[gaze] Cat triggered -> sent CENTER,True to app")
                        popup_sent = True
                        break
                    time.sleep(0.15)
                else:
                    print("[gaze] WARNING: could not send CENTER,True — is the C# app running?")
                    popup_sent = True

        cv2.putText(
            annotated,
            text,
            (90, 60),
            cv2.FONT_HERSHEY_DUPLEX,
            1.6,
            (147, 58, 31),
            2
        )

        left_coords = gaze.pupil_left_coords()

        right_coords = gaze.pupil_right_coords()

        if left_coords:

            cv2.putText(
                annotated,
                f"{left_coords[0]}, {left_coords[1]}",
                (90, 130),
                cv2.FONT_HERSHEY_DUPLEX,
                0.9,
                (147, 58, 31),
                1
            )

        if right_coords:

            cv2.putText(
                annotated,
                f"{right_coords[0]}, {right_coords[1]}",
                (90, 165),
                cv2.FONT_HERSHEY_DUPLEX,
                0.9,
                (147, 58, 31),
                1
            )

        if screen_pt is not None:
            cv2.putText(
                annotated,
                f"Screen gaze: {screen_pt[0]}, {screen_pt[1]}",
                (90, 255),
                cv2.FONT_HERSHEY_DUPLEX,
                0.7,
                (147, 58, 31),
                1,
            )

        cv2.putText(
            annotated,
            "Heatmap on app UI | H: toggle R: reset S: save",
            (90, h - 20),
            cv2.FONT_HERSHEY_DUPLEX,
            0.55,
            (200, 200, 200),
            1,
        )

        cv2.imshow(
            "Gaze Tracking",
            annotated
        )

        key = cv2.waitKey(1) & 0xFF

        if key == 27:
            break

        if key in (ord("h"), ord("H")):
            show_heatmap = not show_heatmap
            send_message("HEATMAP_TOGGLE")

        elif key in (ord("r"), ord("R")):
            heatmap.reset()
            send_message("HEATMAP_RESET")

        elif key in (ord("s"), ord("S")):
            send_message("HEATMAP_SAVE")
            out_path = heatmap_dir / f"gaze_heatmap_{int(time.time())}.png"
            if heatmap.save(out_path):
                print(f"Camera heatmap saved to {out_path}")
            else:
                print("App heatmap saved (heatmaps folder next to the .exe).")

    cap.release()

    cv2.destroyAllWindows()