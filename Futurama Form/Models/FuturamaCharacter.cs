using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Futurama_Form.Models
{
    internal class FuturamaCharacter
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;

        // Propiedad donde viene la URL de la imagen que te interesa
        public string Image { get; set; } = string.Empty;

        // El campo "createdAt" en la respuesta JSON es diferente al estándar de C#
        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; }
    }
}
