namespace SmartDesk.Application.Interfaces;

public interface IMLService
{
    string PredictCategory(string text);
    string PredictPriority(string text);
}
