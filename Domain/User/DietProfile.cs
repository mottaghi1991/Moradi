using Domain.Dr;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;

namespace Domain.User;

public class DietProfile
{
    [Key]
    public int Id { get; set; }

    public int OwnerUserId { get; set; }
    public MyUser OwnerUser { get; set; }

    [Required, MaxLength(200)]
    public string FullName { get; set; }

    [Required, MaxLength(100)]
    public string Relationship { get; set; }

    public Gender Gender { get; set; }
    public DateTime? BirthDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }

    public ICollection<UserDiet> UserDiets { get; set; } = new List<UserDiet>();
}
