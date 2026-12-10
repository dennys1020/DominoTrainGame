using System.Collections.Generic;
using System.Linq;
using NSubstitute;
using NSubstitute.Core;

namespace DominoTrainGame.Server.Application.Tests.Unit.Substitutes;

internal static class ReceivedArguments
{
    public static List<TArgument> FindAll<TArgument>(object substitute) where TArgument : class
    {
        List<TArgument> arguments = new List<TArgument>();

        foreach (ICall receivedCall in substitute.ReceivedCalls())
        {
            arguments.AddRange(receivedCall.GetArguments().OfType<TArgument>());
        }

        return arguments;
    }
}
