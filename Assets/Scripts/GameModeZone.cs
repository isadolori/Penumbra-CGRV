using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GameModeZone : MonoBehaviour
{
    public PlayerController player;
    public CameraModeController cameraController;
    private readonly HashSet<Collider> contacts = new HashSet<Collider>();
    private bool active;
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void OnTriggerEnter(Collider other) { Register(other); }
    void OnTriggerStay(Collider other) { Register(other); }
    void Register(Collider other)
    {
        if (!player || other.GetComponentInParent<PlayerController>() != player) return;
        contacts.Add(other);
        if (active) return;
        active = true;
        player.SetGameMode(GameMode.TopDown);
        if (cameraController) cameraController.SetMode(GameMode.TopDown);
    }
    void OnTriggerExit(Collider other)
    {
        if (!contacts.Remove(other) || contacts.Count != 0) return;
        Restore();
    }
    void FixedUpdate()
    {
        contacts.RemoveWhere(c => !c || !c.enabled || !c.gameObject.activeInHierarchy);
        if (active && contacts.Count == 0) Restore();
    }
    void OnDisable() { contacts.Clear(); if (active) Restore(); }
    void Restore()
    {
        active = false;
        if (player) player.SetGameMode(GameMode.Platformer);
        if (cameraController) cameraController.SetMode(GameMode.Platformer);
    }
}
