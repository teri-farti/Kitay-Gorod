using UnityEngine; // Подключаем основные возможности Unity.
using UnityEngine.InputSystem; // Подключаем новый Input System Package.

public class PlayerController : MonoBehaviour // Создаём класс управления персонажем.
{
    public float moveSpeed = 5f; // Скорость обычного движения.
    public float jumpForce = 6f; // Сила прыжка.
    public float gravity = -20f; // Сила притяжения персонажа к земле.
    public float dashSpeed = 12f; // Скорость движения во время рывка.
    public float dashDuration = 0.25f; // Продолжительность рывка.
    public float dashCooldown = 1f; // Время восстановления рывка.

    private CharacterController controller; // Ссылка на контроллер персонажа.
    private Vector3 verticalVelocity; // Хранит вертикальную скорость.
    private Vector3 dashDirection; // Хранит направление рывка.
    private bool isDashing = false; // Показывает, выполняется ли рывок.
    private float dashTimer = 0f; // Считает время выполнения рывка.
    private float cooldownTimer = 0f; // Считает время восстановления рывка.

    void Start() // Метод запускается при старте игры.
    {
        controller = GetComponent<CharacterController>(); // Получаем Character Controller с объекта Player.
    }

    void Update() // Метод выполняется каждый кадр.
    {
        if (cooldownTimer > 0f) // Проверяем, идёт ли восстановление рывка.
        {
            cooldownTimer -= Time.deltaTime; // Уменьшаем время восстановления.
        }

        if (isDashing) // Проверяем, выполняется ли сейчас рывок.
        {
            dashTimer -= Time.deltaTime; // Уменьшаем время рывка.
            controller.Move(dashDirection * dashSpeed * Time.deltaTime); // Перемещаем персонажа в направлении рывка.

            if (dashTimer <= 0f) // Проверяем, закончился ли рывок.
            {
                isDashing = false; // Завершаем рывок.
                cooldownTimer = dashCooldown; // Запускаем восстановление рывка.
            }

            return; // Пропускаем обычное управление до завершения рывка.
        }

        float horizontal = 0f; // Переменная для горизонтального ввода.
        float vertical = 0f; // Переменная для вертикального ввода.

        if (Keyboard.current != null) // Проверяем, подключена ли клавиатура.
        {
            // Считываем движение по горизонтали (A/D и стрелки).
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;

            // Считываем движение по вертикали (W/S и стрелки).
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
        }

        Vector3 movement = new Vector3(horizontal, 0f, vertical); // Формируем направление движения.
        movement = Vector3.ClampMagnitude(movement, 1f); // Ограничиваем длину вектора, чтобы по диагонали не было ускорения.

        controller.Move(movement * moveSpeed * Time.deltaTime); // Перемещаем персонажа.

        if (controller.isGrounded && verticalVelocity.y < 0f) // Проверяем, стоит ли персонаж на земле.
        {
            verticalVelocity.y = -2f; // Удерживаем персонажа на поверхности.
        }

        // Проверяем нажатие пробела на земле.
        if (controller.isGrounded && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpForce * -2f * gravity); // Рассчитываем начальную скорость прыжка.
        }

        verticalVelocity.y += gravity * Time.deltaTime; // Применяем гравитацию.
        controller.Move(verticalVelocity * Time.deltaTime); // Выполняем вертикальное перемещение.

        // Проверяем нажатие Left Shift и доступность рывка.
        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame && cooldownTimer <= 0f)
        {
            StartDash(movement); // Запускаем рывок в выбранном направлении.
        }
    }

    void StartDash(Vector3 direction) // Метод запуска рывка.
    {
        if (direction.sqrMagnitude < 0.01f) // Проверяем, нажаты ли клавиши движения.
        {
            direction = transform.forward; // Если движения нет, используем направление вперёд.
        }

        dashDirection = direction.normalized; // Сохраняем нормализованное направление рывка.
        isDashing = true; // Включаем режим рывка.
        dashTimer = dashDuration; // Устанавливаем продолжительность рывка.
    }
}
