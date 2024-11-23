import cv2
import mediapipe as mp
import socket
mp_drawing = mp.solutions.drawing_utils
mp_hands = mp.solutions.hands

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
server_address_port = ("127.0.0.1",5052)

# For webcam input:
cap = cv2.VideoCapture(0)
with mp_hands.Hands(
    min_detection_confidence=0.5,
    min_tracking_confidence=0.5) as hands:
  while cap.isOpened():
    success, image = cap.read()
    if not success:
      print("Ignoring empty camera frame.")
      # If loading a video, use 'break' instead of 'continue'.
      continue

    # Flip the image horizontally for a later selfie-view display, and convert
    # the BGR image to RGB.
    image = cv2.cvtColor(cv2.flip(image, 1), cv2.COLOR_BGR2RGB)
    # To improve performance, optionally mark the image as not writeable to
    # pass by reference.
    image.flags.writeable = False
    results = hands.process(image)
    image_height, image_width, _ = image.shape
    # Draw the hand annotations on the image.
    image.flags.writeable = True
    image = cv2.cvtColor(image, cv2.COLOR_RGB2BGR)
    if results.multi_hand_world_landmarks:
      
      for idx, hand_landmarks in enumerate(results.multi_hand_world_landmarks):
        #print(results.multi_hand_landmarks[0].landmark)
        meta_carpal = results.multi_hand_landmarks[idx].landmark[0]
        print("hand", idx+1)
        # Here is How to Get All the Coordinates
        handArray = []
        hand_data_string = ""
        #print(hand_landmarks)
        for ids, landmrk in enumerate(hand_landmarks.landmark):
            
            cx, cy, cz = landmrk.x , landmrk.y, landmrk.z
            hand_data_string += f"{cx},{cy},{cz},"
        
        
        hand_data_string += f"{meta_carpal.x},{meta_carpal.y},{meta_carpal.z}"
        print(f"{meta_carpal.x},{meta_carpal.y},{meta_carpal.z},")
            
        

          

        sock.sendto(str.encode(hand_data_string),server_address_port)


        for idx, hand_landmarks in enumerate(results.multi_hand_landmarks):
           for ids, landmrk in enumerate(hand_landmarks.landmark):
             pass

        mp_drawing.draw_landmarks(
            image, hand_landmarks, mp_hands.HAND_CONNECTIONS)
      
      
       
        
    cv2.imshow('MediaPipe Hands', image)
    if cv2.waitKey(5) & 0xFF == 27:
      break
cap.release()