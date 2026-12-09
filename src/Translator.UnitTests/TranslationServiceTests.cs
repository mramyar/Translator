using Microsoft.Extensions.Options;
using Moq;
using Translator.Api.Configuration;
using Translator.Api.Database.Data;
using Translator.Api.Entities;
using Translator.Api.Models;
using Translator.Api.Providers;
using Translator.Api.Services;

namespace Translator.UnitTests
{
    public class TranslationServiceTests
    {
        [Fact]
        public async Task TranslateAsync_ValidRequest_ReturnsResponseAndPersistsRecord()
        {
            var provider = new Mock<ITranslationProvider>(MockBehavior.Strict);
            provider
                .Setup(x => x.TranslateAsync("Hello", "fr", CancellationToken.None))
                .ReturnsAsync("Bonjour");

            TranslationRecord? savedRecord = null;
            var repository = new Mock<ITranslationRepository>(MockBehavior.Strict);
            repository
                .Setup(x => x.AddAsync(It.IsAny<TranslationRecord>(), CancellationToken.None))
                .Callback<TranslationRecord, CancellationToken>((record, _) => savedRecord = record)
                .Returns(Task.CompletedTask);

            var service = CreateService(provider.Object, repository.Object);

            var result = await service.TranslateAsync(new CreateTranslationRequest
            {
                Text = "  Hello  ",
                TargetLanguage = " FR "
            }, CancellationToken.None);

            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal("Hello", result.OriginalText);
            Assert.Equal("Bonjour", result.TranslatedText);
            Assert.Equal("en", result.SourceLanguage);
            Assert.Equal("fr", result.TargetLanguage);
            Assert.NotNull(savedRecord);
            Assert.Equal(result.Id, savedRecord.Id);
            Assert.Equal(result.OriginalText, savedRecord.OriginalText);
            Assert.Equal(result.TranslatedText, savedRecord.TranslatedText);

            provider.Verify(x => x.TranslateAsync("Hello", "fr", CancellationToken.None), Times.Once);
            repository.Verify(x => x.AddAsync(It.IsAny<TranslationRecord>(), CancellationToken.None), Times.Once);
        }

        [Fact]
        public async Task TranslateAsync_EmptyText_ThrowsArgumentException()
        {
            var provider = new Mock<ITranslationProvider>(MockBehavior.Strict);
            var repository = new Mock<ITranslationRepository>(MockBehavior.Strict);
            var service = CreateService(provider.Object, repository.Object);

            await Assert.ThrowsAsync<ArgumentException>(() => service.TranslateAsync(
                new CreateTranslationRequest { Text = " ", TargetLanguage = "fr" },
                CancellationToken.None));

            provider.VerifyNoOtherCalls();
            repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task TranslateAsync_UnsupportedLanguage_ThrowsNotSupportedException()
        {
            var provider = new Mock<ITranslationProvider>(MockBehavior.Strict);
            var repository = new Mock<ITranslationRepository>(MockBehavior.Strict);
            var service = CreateService(provider.Object, repository.Object);

            await Assert.ThrowsAsync<NotSupportedException>(() => service.TranslateAsync(
                new CreateTranslationRequest { Text = "Hello", TargetLanguage = "de" },
                CancellationToken.None));

            provider.VerifyNoOtherCalls();
            repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetHistoryAsync_RecordsExist_ReturnsMappedHistory()
        {
            var record = new TranslationRecord
            {
                Id = Guid.NewGuid(),
                OriginalText = "Hello",
                TranslatedText = "Bonjour",
                SourceLanguage = "en",
                TargetLanguage = "fr",
                CreatedAtUtc = DateTime.UtcNow
            };

            var provider = new Mock<ITranslationProvider>(MockBehavior.Strict);
            var repository = new Mock<ITranslationRepository>(MockBehavior.Strict);
            repository
                .Setup(x => x.GetAllAsync(CancellationToken.None))
                .ReturnsAsync(new[] { record });

            var service = CreateService(provider.Object, repository.Object);

            var result = await service.GetHistoryAsync(CancellationToken.None);

            var translation = Assert.Single(result.Translations);
            Assert.Equal(1, result.TotalCount);
            Assert.Equal("Hello", translation.OriginalText);
            Assert.Equal("Bonjour", translation.TranslatedText);
            Assert.Equal("fr", translation.TargetLanguage);

            repository.Verify(x => x.GetAllAsync(CancellationToken.None), Times.Once);
        }

        private static TranslationService CreateService(
            ITranslationProvider provider,
            ITranslationRepository repository)
        {
            var options = Options.Create(new TranslationOptions
            {
                SourceLanguage = "en",
                SupportedTargetLanguages = ["fr"]
            });

            return new TranslationService(provider, repository, options);
        }
    }
}
