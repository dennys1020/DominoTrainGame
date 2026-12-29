using System.Text;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Security;

public sealed class VerificationCodeGenerator : IVerificationCodeGenerator
{
    private const uint DigitCount = 10;

    public string Generate()
    {
        StringBuilder code = new StringBuilder(GameRules.VerificationCodeLength);

        for (int digitIndex = CollectionIndex.First; digitIndex < GameRules.VerificationCodeLength; digitIndex++)
        {
            code.Append(SecureRandomNumber.Next(DigitCount));
        }

        string verificationCode = code.ToString();
        return verificationCode;
    }
}
