using System.ComponentModel.DataAnnotations;
using CineAboutApp.Models.Enums;

namespace CineAboutApp.Models.Requests.Reminder
{
    public class ReminderInsertRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Naslov nije odabran.")]
        public int TmdbId { get; set; }

        [EnumDataType(typeof(ReminderMediaType), ErrorMessage = "Vrsta naslova nije ispravna.")]
        public ReminderMediaType MediaType { get; set; }

        [Range(0, 10000, ErrorMessage = "Broj sezone nije ispravan.")]
        public int? SeasonNumber { get; set; }

        [Range(1, 100000, ErrorMessage = "Broj epizode nije ispravan.")]
        public int? EpisodeNumber { get; set; }
    }
}
