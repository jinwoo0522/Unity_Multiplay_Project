using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class TeleportTrigger : MonoBehaviour
{
    [SerializeField] private Transform _destination;

    private void OnTriggerEnter(Collider other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null || !player.IsSpawned || !player.IsServer)
            return;

        player.GetComponent<PlayerMovement>().Teleport(_destination.position);
    }
}
