using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    /// <summary>Módulo (UFCD) da componente tecnológica de um curso, com o número oficial e as horas.</summary>
    public class Modulo
    {
        public int Id { get; set; }

        /// <summary>Número oficial do módulo (UFCD), por exemplo "10788".</summary>
        [Required]
        public string Codigo { get; set; } = "";

        [Required]
        public string Nome { get; set; } = "";

        public int Horas { get; set; }

        /// <summary>Falso nos módulos opcionais (a escola escolhe quais dá).</summary>
        public bool Obrigatorio { get; set; } = true;

        public int CursoId { get; set; }
        public Curso? Curso { get; set; }
    }
}
