using UnityEngine;
using UnityEngine.InputSystem;

public class FusePuzzle : MonoBehaviour
{
    public Camera playerCamera;
    public GameObject[] fuses;
    public AudioSource fuseBox;
    public AudioSource cabinet;
    public Transform cabinetDoor;
    public GameObject basementKey;
    public BasementDoor exit;
    public Renderer[] fuseLights;
    public Renderer cabinetLight;
    public Material powered;
    public AudioClip activation, keyJingle;
    public Texture2D fuseIcon, keyIcon;

    private int carried, installed;
    private string prompt, feedback;
    private float feedbackUntil;
    private bool keyAnnounced;

    private void Update()
    {
        bool hasKey = exit.keyPickup.hasKey;
        if (hasKey && !keyAnnounced)
        {
            keyAnnounced = true;
            GetComponent<AudioSource>().PlayOneShot(keyJingle);
            ShowMessage("Basement key collected");
        }

        prompt = null;
        Transform view = playerCamera.transform;
        if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, exit.interactionDistance))
            return;

        Transform target = hit.transform;
        if (target.IsChildOf(exit.transform) && !exit.IsOpen)
            prompt = hasKey ? "[E]  Open door" : "Basement key required";
        if (hit.distance > exit.keyPickup.pickupDistance)
            return;

        bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        if (target == basementKey.transform)
            prompt = "[E]  Pick up basement key";
        if (installed == fuses.Length)
            return;

        if (target.IsChildOf(cabinet.transform))
            prompt = "Cabinet locked  ·  Requires power";
        else if (target == fuseBox.transform)
        {
            prompt = carried > 0 ? $"[E]  Insert fuses  ({installed}/2)" : $"Fuses installed  {installed}/2";
            if (pressed && carried > 0)
                InstallFuses();
        }
        else if (System.Array.IndexOf(fuses, target.gameObject) >= 0)
        {
            prompt = "[E]  Pick up fuse";
            if (pressed)
            {
                target.gameObject.SetActive(false);
                carried++;
                ShowMessage($"Fuse collected  {installed + carried}/2");
            }
        }
    }

    private void InstallFuses()
    {
        while (carried > 0)
        {
            fuseLights[installed++].sharedMaterial = powered;
            carried--;
        }
        if (installed < fuses.Length)
        {
            ShowMessage("Fuse installed  1/2");
            return;
        }

        fuseBox.Stop();
        fuseBox.PlayOneShot(activation);
        cabinet.Play();
        cabinet.PlayOneShot(exit.doorSound.clip, .35f);
        cabinetLight.sharedMaterial = powered;
        cabinet.GetComponent<Animation>().Play();
        basementKey.SetActive(true);
        ShowMessage("Cabinet unlocked");
    }

    private void ShowMessage(string message)
    {
        feedback = message;
        feedbackUntil = Time.time + 2f;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        var style = new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 40, 15, 26)
        };
        style.normal.textColor = new Color(.88f, .85f, .76f);
        if (keyAnnounced || carried > 0)
        {
            GUI.color = new Color(.88f, .85f, .76f, .85f);
            GUI.DrawTexture(new Rect(24, Screen.height - 64, 40, 40), keyAnnounced ? keyIcon : fuseIcon);
            GUI.color = Color.white;
            if (carried > 0)
                GUI.Label(new Rect(65, Screen.height - 64, 60, 40), $"{carried}/2", style);
        }

        string message = Time.time < feedbackUntil ? feedback : prompt;
        if (string.IsNullOrEmpty(message))
            return;
        Rect area = new Rect(0, Screen.height * .78f, Screen.width, 44);
        GUI.color = Color.black;
        GUI.Label(area, message, style);
        GUI.color = Color.white;
        area.y -= 2;
        GUI.Label(area, message, style);
    }
}
