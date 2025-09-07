using Unity.Netcode.Components;
using UnityEngine.InputSystem;

public class ClientNetworkTransform : NetworkTransform
{
    // Esta clase hereda de NetworkTransform y se usa para que el cliente (jugador) pueda controlar su vehiculo
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}
