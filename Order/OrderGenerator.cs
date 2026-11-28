using System;

/// <summary>
/// Генератор заказов для одного узла.
/// Время — в МИНУТАХ от начала симуляции.
/// Окна (8..20) проверяются по ЧАСУ СУТОК (0..24).
/// </summary>
public class OrderGenerator
{
    private readonly NodeComponent _node;
    private readonly bool _isHotSource;
    private readonly float _hotIntensity; 
    private readonly float _coldIntensity;
    private readonly System.Random _rng;

    private const float MinutesPerHour = 60f;
    private const float HoursPerDay = 24f;
    private const float HotStartHour = 8f;
    private const float HotEndHour = 20f;

    public OrderGenerator(DeliverySettings config, NodeComponent node, bool isHotSource, int seed)
    {
        _node = node;
        _isHotSource = isHotSource;
        _hotIntensity  = config.intensityHot;
        _coldIntensity = config.intensityCold;
        _rng = new System.Random(seed);
    }

    public int Node => _node.NodeId;
    public SimEvent CreateSpawnEvent(float currentTime)
    {
        float nextTime = SampleNextOrderTime(currentTime);
        return new SimEvent(nextTime,EventType.OrderSpawn,-1,Node);
    }

    public void SpawnOrder()
    {
        _node.AddOrder();
    }
    /// <summary>
    /// Время следующего заказа (в МИНУТАХ от начала симуляции).
    /// </summary>
    /// <param name="currentTime">Текущее время в МИНУТАХ.</param>
    public float SampleNextOrderTime(float currentTime)
    {
        if (!_isHotSource)
            return currentTime + ExpSampleMinutes(_coldIntensity);

        float hourOfDay = (currentTime / MinutesPerHour) % HoursPerDay;

        if (hourOfDay < HotStartHour)
        {
            float t = currentTime + ExpSampleMinutes(_coldIntensity);
            float hourAtT = (t / MinutesPerHour) % HoursPerDay;

            if (hourAtT < HotStartHour) return t;

            float startOfHotWindow = GetStartOfHour(currentTime, HotStartHour);
            return startOfHotWindow + ExpSampleMinutes(_hotIntensity);
        }

        if (hourOfDay < HotEndHour)
        {
            float t = currentTime + ExpSampleMinutes(_hotIntensity);
            float hourAtT = (t / MinutesPerHour) % HoursPerDay;

            if (hourAtT < HotEndHour) return t;

            float endOfHotWindow = GetStartOfHour(currentTime, HotEndHour);
            return endOfHotWindow + ExpSampleMinutes(_coldIntensity);
        }

        return currentTime + ExpSampleMinutes(_coldIntensity);
    }

    /// <summary>
    /// Абсолютное время (в минутах) ближайшего момента >= currentTime,
    /// когда час суток = targetHour (0..24).
    /// Корректно работает на любых сутках, включая переход через полночь.
    /// </summary>
    private float GetStartOfHour(float currentTime, float targetHour)
    {
        float currentHourOfDay = (currentTime / MinutesPerHour) % HoursPerDay;

        float deltaHours = targetHour - currentHourOfDay;
        if (deltaHours <= 0f)
            deltaHours += HoursPerDay;

        return currentTime + deltaHours * MinutesPerHour;
    }

    /// <summary>
    /// Экспоненциальная выборка в МИНУТАХ.
    /// λ — событий/час. Возвращает dt в минутах.
    /// </summary>
    private float ExpSampleMinutes(float lambdaPerHour)
    {
        if (lambdaPerHour <= 0f) return float.PositiveInfinity;

        float u = (float)_rng.NextDouble();
        if (u <= 0f) u = 1e-6f;

        float dtHours = -MathF.Log(u) / lambdaPerHour;
        return dtHours * MinutesPerHour;
    }
}