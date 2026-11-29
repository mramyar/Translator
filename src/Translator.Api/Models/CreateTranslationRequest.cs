using System.ComponentModel.DataAnnotations;

namespace Translator.Api.Models
{
    public class CreateTranslationRequest
    {
        [Required]
        [StringLength(5000, MinimumLength = 1)]
        public string Text { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 2)]
        public string TargetLanguage { get; set; }
    }
}
