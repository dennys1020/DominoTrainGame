using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Service.DataContracts;

namespace DominoTrainGame.Server.Service.Mapping;

internal static class MatchResultSaveCodeMapper
{
    public static MatchResultSaveCode ToSaveCode(MatchResultSaveStatus saveStatus)
    {
        MatchResultSaveCode saveCode;

        switch (saveStatus)
        {
            case MatchResultSaveStatus.Success:
                saveCode = MatchResultSaveCode.Saved;
                break;
            case MatchResultSaveStatus.Pending:
                saveCode = MatchResultSaveCode.Pending;
                break;
            default:
                saveCode = MatchResultSaveCode.NotSaved;
                break;
        }

        return saveCode;
    }
}
