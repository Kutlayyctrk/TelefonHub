using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.TodoItem
{
    public class TodoItemCreateDto : BaseDto
    {
        [Required(ErrorMessage = "Baþlýk zorunludur.")]
        [MaxLength(250, ErrorMessage = "Baþlýk en fazla 250 karakter olabilir.")]
        [Display(Name = "Baþlýk")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Açýklama")]
        [MaxLength(1000, ErrorMessage = "Açýklama en fazla 1000 karakter olabilir.")]
        public string? Description { get; set; }

        [Display(Name = "Bitiþ Tarihi")]
        public DateTime? DueDate { get; set; }
    }

    public class TodoItemUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Baþlýk zorunludur.")]
        [MaxLength(250, ErrorMessage = "Baþlýk en fazla 250 karakter olabilir.")]
        [Display(Name = "Baþlýk")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Açýklama")]
        [MaxLength(1000, ErrorMessage = "Açýklama en fazla 1000 karakter olabilir.")]
        public string? Description { get; set; }

        [Display(Name = "Bitiþ Tarihi")]
        public DateTime? DueDate { get; set; }

        public bool IsCompleted { get; set; }
    }

    public class TodoItemDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }

    public class TodoItemReadDto : BaseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class TodoItemToggleRequest
    {
        public int Id { get; set; }
    }
}
