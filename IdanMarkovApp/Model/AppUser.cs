using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdanMarkovApp.Model
{
	public class AppUser
	{
		public string Id { get; set; } = string.Empty;
		public string? FirstName { get; set; }
		public string? LastName { get; set; }
		public string? UserEmail { get; set; }
		public string? UserPassword { get; set; }
		public string? UserMobile { get; set; }
		public string? UBDate { get; set; }
		public string? RegDate { get; set; }
		public bool IsAdmin { get; set; } = false;
		public string? ImageBase64 { get; set; }
	}
}
