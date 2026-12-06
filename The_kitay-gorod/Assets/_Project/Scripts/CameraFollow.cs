using UnityEngine; // Подключаем основные возможности Unity.

public class CameraFollow : MonoBehaviour // Создаём класс управления камерой.
{
    public Transform target; // Ссылка на объект, за которым следует камера.
    public Vector3 offset = new Vector3(0f, 4f, -6f); // Задаём положение камеры относительно персонажа.
    public float smoothSpeed = 8f; // Задаём скорость плавного перемещения камеры.
    public float lookHeight = 1.2f; // Высота точки, на которую смотрит камера.

    void LateUpdate() // Выполняем обновление камеры после перемещения персонажа.
    {
        if (target == null) // Проверяем, назначен ли объект наблюдения.
        {
            return; // Если объект не назначен, прекращаем выполнение метода.
        }

        Vector3 desiredPosition = target.position + offset; // Рассчитываем желаемое положение камеры.

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime); // Плавно перемещаем камеру.

        Vector3 lookPosition = target.position + Vector3.up * lookHeight; // Определяем точку, на которую должна смотреть камера.

        transform.LookAt(lookPosition); // Направляем камеру на персонажа.
    }
}
