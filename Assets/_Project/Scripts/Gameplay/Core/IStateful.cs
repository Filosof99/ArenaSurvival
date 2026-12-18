namespace ArenaSurvival.Gameplay.Core
{
    /// <summary>
    /// Общий контракт объекта, который может сообщить
    /// читаемое имя своего текущего состояния.
    ///
    /// Каждый объект может иметь собственный enum состояний.
    /// Интерфейс не требует использовать одинаковый enum.
    /// </summary>
    public interface IStateful
    {
        string CurrentStateName { get; }
    }
}
