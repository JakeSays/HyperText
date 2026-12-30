namespace HyperText.Dom.Svg;

/// <summary>The unit of an angle.</summary>
public enum AngleUnit
{
    /// <summary>A number alone, which means degrees.</summary>
    None,

    /// <summary><c>deg</c>, of which 360 are a full turn.</summary>
    Degree,

    /// <summary><c>rad</c>, of which 2π are a full turn.</summary>
    Radian,

    /// <summary><c>grad</c>, of which 400 are a full turn.</summary>
    Gradian,

    /// <summary><c>turn</c>, a full turn.</summary>
    Turn,
}
