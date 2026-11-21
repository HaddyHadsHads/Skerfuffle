
using Fusion;
using UnityEngine;

public class PlayerSlot : NetworkBehaviour
{
    [Networked]
    public int SlotNumber { get; set; }
}
