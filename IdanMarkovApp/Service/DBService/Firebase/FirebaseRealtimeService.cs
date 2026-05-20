using Firebase.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdanMarkovApp.Service.DBService.Firebase
{
	public class FirebaseRealtimeService : IDbInstance
	{
		protected FirebaseClient? _firebaseClient;

		public FirebaseRealtimeService()
		{
			// Fail fast with a clear message if FirebaseConfig.cs hasn't been filled in.
			FirebaseConfig.EnsureConfigured();

			// DatabaseUrl lives in Service/DBService/Firebase/FirebaseConfig.cs
			_firebaseClient = new FirebaseClient(FirebaseConfig.DatabaseUrl);
		}

		public string Info()
		{
			return "Type: Google Firebase RealTime Database client";
		}
	}
}
