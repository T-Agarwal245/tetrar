using System.Globalization;
using UnityEngine;

public class HandTracking : MonoBehaviour
{
    public float speedMultiplier = 20f;
    public UDPRecieve udpReciever;
    public GameObject[] handPoints;
    public GameObject mainPoint;

    private const int LandmarkCount = 21;
    private readonly Vector3[] pose = new Vector3[LandmarkCount + 1];
    private ObjectDetector hand;
    private float lastFrame = float.NegativeInfinity;
    public bool Tracking => hand && hand.isActiveAndEnabled;
    public bool Pinching => Tracking && hand.Pinching;
    public bool Holding => Tracking && hand.Holding;

    private void Start()
    {
        if (!Application.isBatchMode && TrackerPreview.AutoStart && !GetComponent<TrackerPreview>())
            gameObject.AddComponent<TrackerPreview>();
    }

    private void Awake()
    {
        if (!udpReciever) udpReciever = GetComponent<UDPRecieve>();
        if (!udpReciever || handPoints == null || handPoints.Length < LandmarkCount ||
            System.Array.Exists(handPoints, point => !point))
        {
            Debug.LogWarning("The UDP receiver or hand landmarks are not connected.", this);
            enabled = false;
            return;
        }

        hand = handPoints[0].GetComponentInParent<ObjectDetector>();
        if (hand)
        {
            hand.wrist = handPoints[0];
            hand.thumb = handPoints[4];
            hand.finger = handPoints[8];
            hand.gameObject.SetActive(false);
        }
    }

    // 21 world landmarks in metres, followed by the wrist in image coordinates.
    public static bool TryParse(string packet, Vector3[] result)
    {
        if (string.IsNullOrWhiteSpace(packet) || result == null || result.Length < LandmarkCount + 1)
            return false;
        string[] fields = packet.Trim().TrimEnd(',').Split(',');
        if (fields.Length != (LandmarkCount + 1) * 3) return false;

        for (int i = 0; i < fields.Length; i++)
        {
            if (!float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                || float.IsNaN(value) || Mathf.Abs(value) > 2f) return false;
            result[i / 3][i % 3] = value;
        }
        return true;
    }

    private void Update()
    {
        if (udpReciever.TryRead(out string packet) && TryParse(packet, pose))
        {
            Vector3 wrist = pose[LandmarkCount];
            Vector3 anchor = new Vector3(wrist.x, -wrist.y, 0) * speedMultiplier;
            for (int i = 0; i < LandmarkCount; i++)
            {
                Vector3 relative = (pose[i] - pose[0]) * 20f;
                relative.y = -relative.y;
                handPoints[i].transform.localPosition = anchor + relative;
            }
            lastFrame = Time.unscaledTime;
            if (hand && !hand.gameObject.activeSelf) hand.gameObject.SetActive(true);
        }
        else if (hand && hand.gameObject.activeSelf && Time.unscaledTime - lastFrame > 0.35f)
        {
            hand.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (hand) hand.gameObject.SetActive(false);
        lastFrame = float.NegativeInfinity;
    }
}
