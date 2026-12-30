using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Features.V1.Ping;
using Personix.Mediator;

namespace Personix.Application.Tests;

/// <summary>
/// The Application layer registers its business mediator as a keyed <see cref="ISender"/> and routes
/// a request to its handler through the pipeline. These use the <c>Ping</c> scaffold to prove the
/// wiring before real business handlers exist.
/// </summary>
public sealed class ApplicationMediatorTests
{
    [Fact]
    public async Task AddApplicationLayer_RegistersKeyedMediator_ThatHandlesPing()
    {
        var provider = new ServiceCollection().AddApplicationLayer().BuildServiceProvider();
        var sender = provider.GetRequiredKeyedService<ISender>(ApplicationServiceRegistration.MediatorKey);

        var response = await sender.Send(new PingRequest("hello"));

        response.Message.ShouldBe("hello");
        // TODO(pavel): "tady si zapoměnla......" — nerozluštil jsem, co má přibýt. Test prochází a
        // ověřuje, že keyed mediator zvládne Ping. Chybí ti tu assert na Sender (PingRequest má druhý
        // parametr), nebo něco jiného?
    }

    [Fact]
    public async Task Pipeline_WrapsHandler_AroundTheRequest()
    {
        var recorder = new Recorder();
        var provider = new ServiceCollection()
            .AddSingleton(recorder)
            .AddMediator("test", configure => configure
                .RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly)
                .AddBehavior(typeof(RecordingBehavior<,>)))
            .BuildServiceProvider();
        var sender = provider.GetRequiredKeyedService<ISender>("test");

        var response = await sender.Send(new PingRequest("hi"));

        response.Message.ShouldBe("hi");
        recorder.Log.ShouldBe(["before", "after"]); // behavior surrounds the handler call
    }

    private sealed class Recorder
    {
        public List<string> Log { get; } = [];
    }

    private sealed class RecordingBehavior<TRequest, TResponse>(Recorder recorder)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public async Task<TResponse> Handle(
            TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            recorder.Log.Add("before");
            var response = await next();
            recorder.Log.Add("after");
            return response;
        }
    }
}
