
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    public float velocidad = 5f;

    public int frutasRecolectadas = 0;
    public int vidas = 3;

    public bool esInvisible = false;

    private Rigidbody2D rb;
    private Vector2 movimiento;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        movimiento = Vector2.zero;

        // Movimiento con las flechas
        if (Keyboard.current.leftArrowKey.isPressed)
        {
            movimiento.x = -1;
        }

        if (Keyboard.current.rightArrowKey.isPressed)
        {
            movimiento.x = 1;
        }

        if (Keyboard.current.upArrowKey.isPressed)
        {
            movimiento.y = 1;
        }

        if (Keyboard.current.downArrowKey.isPressed)
        {
            movimiento.y = -1;
        }

        // También permite usar WASD
        if (Keyboard.current.aKey.isPressed)
        {
            movimiento.x = -1;
        }

        if (Keyboard.current.dKey.isPressed)
        {
            movimiento.x = 1;
        }

        if (Keyboard.current.wKey.isPressed)
        {
            movimiento.y = 1;
        }

        if (Keyboard.current.sKey.isPressed)
        {
            movimiento.y = -1;
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = movimiento.normalized * velocidad;
    }

    public void RecogerFruta()
    {
        frutasRecolectadas++;

        Debug.Log("Frutas recolectadas: " + frutasRecolectadas);
    }

    public void PerderVida()
    {
        vidas--;

        Debug.Log("Vidas restantes: " + vidas);
    }
}