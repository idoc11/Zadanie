namespace AutoService.BusinessLogic.Models
{
    /// <summary>
    /// Результат операции бизнес-логики: успех/ошибка + сообщение для пользователя.
    /// Позволяет UI показывать уведомления, не разбирая исключения.
    /// </summary>
    public class OperationResult
    {
        public bool Success { get; }
        public string Message { get; }
        /// <summary>Идентификатор созданной записи (если операция что-то создавала).</summary>
        public int Id { get; }

        private OperationResult(bool success, string message, int id = 0)
        {
            Success = success;
            Message = message;
            Id = id;
        }

        public static OperationResult Ok(string message, int id = 0) => new OperationResult(true, message, id);
        public static OperationResult Fail(string message) => new OperationResult(false, message);

        public override string ToString() => Message;
    }
}
