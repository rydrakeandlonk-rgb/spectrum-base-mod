namespace Spectrum.BaseMod.Protocol;

/// <summary>A small logging boundary implemented by each loader adapter.</summary>
public interface IBaseModLogger
{
    void Info(string message);
    void Warning(string message);
    void Error(string message);
}
