using System.Text;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services
{
    public class AIService: IAIService
    {
        private readonly OllamaApiClient _ollamaClient;

        public AIService(IConfiguration configuration)
        {
            var url = configuration["Ollama:Url"];
            var modelName = configuration["Ollama:Model"] ?? throw new InvalidOperationException("Ollama model not configured!");

            _ollamaClient = new OllamaApiClient(url)
            {
                SelectedModel = modelName
            };
        }

        public async Task<string> TranslateAsync(
            string text,
            string targetLanguage,
            string? sourceLanguage = null,
            CancellationToken cancellationToken = default,
            string? contextTag = null)
        {

          var prompt = TranslationPrompt.Build(text, targetLanguage, sourceLanguage, contextTag);

          var sb = new StringBuilder();

          await foreach (var stream in _ollamaClient.GenerateAsync(prompt, cancellationToken: cancellationToken))
          {
              if (stream?.Response != null) sb.Append(stream.Response);
          }

          return TranslationPrompt.CleanResponse(sb.ToString());
        }
    }
}
