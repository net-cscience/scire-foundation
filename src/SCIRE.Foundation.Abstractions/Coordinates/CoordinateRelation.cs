namespace SCIRE.Foundation.Abstractions.Coordinates;

/// <summary>The result of comparing two coordinate values.</summary>
public enum CoordinateRelation
{
    /// <summary>The values match under the applied tolerance.</summary>
    Equal,

    /// <summary>The values differ under the applied tolerance.</summary>
    NotEqual
}