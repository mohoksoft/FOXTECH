using System.Collections.Concurrent;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Prijava važi samo dok je aplikacija otvorena u browseru. Svaka prijava dobija svoj ID (claim u kolačiću),
	/// a server prati da li za nju postoji otvorena veza (Blazor circuit). Kad se poslednji tab zatvori,
	/// prijava ističe posle kratkog odlaganja (dovoljno za F5), pa sledeće otvaranje aplikacije traži login,
	/// čak i ako browser sačuva kolačić. Restart aplikacije (publish, recikliranje app pool-a) poništava sve prijave.
	/// </summary>
	public class AktivnePrijave
	{
		public const string ClaimTip = "FoxShop.Prijava";

		// Koliko prijava sme da bude bez otvorene veze: osvežavanje stranice i prelazak sa logina na prvu stranicu.
		private static readonly TimeSpan Odlaganje = TimeSpan.FromSeconds(15);

		private sealed class Stanje
		{
			public int Veze;
			public DateTime Prekinuto;
		}

		private readonly ConcurrentDictionary<string, Stanje> _prijave = new();

		public string Nova()
		{
			Ocisti();
			var id = Guid.NewGuid().ToString("N");
			_prijave[id] = new Stanje { Prekinuto = DateTime.UtcNow };
			return id;
		}

		public bool JeAktivna(string? id)
		{
			if (id is null || !_prijave.TryGetValue(id, out var stanje))
				return false;

			lock (stanje)
			{
				if (stanje.Veze > 0 || DateTime.UtcNow - stanje.Prekinuto < Odlaganje)
					return true;
			}

			_prijave.TryRemove(id, out _);
			return false;
		}

		public void Ukloni(string? id)
		{
			if (id is not null)
				_prijave.TryRemove(id, out _);
		}

		internal void VezaUspostavljena(string id)
		{
			if (_prijave.TryGetValue(id, out var stanje))
				lock (stanje) stanje.Veze++;
		}

		internal void VezaPrekinuta(string id)
		{
			if (!_prijave.TryGetValue(id, out var stanje))
				return;

			lock (stanje)
			{
				if (stanje.Veze > 0)
					stanje.Veze--;
				stanje.Prekinuto = DateTime.UtcNow;
			}
		}

		// Prijave čiji browser se više nije vratio.
		private void Ocisti()
		{
			foreach (var (id, stanje) in _prijave)
			{
				lock (stanje)
				{
					if (stanje.Veze > 0 || DateTime.UtcNow - stanje.Prekinuto < Odlaganje)
						continue;
				}
				_prijave.TryRemove(id, out _);
			}
		}
	}

	/// <summary>Javlja AktivnePrijave kad se veza taba sa serverom otvori ili zatvori.</summary>
	public class PrijavaCircuitHandler : CircuitHandler
	{
		private readonly AktivnePrijave _prijave;
		private readonly AuthenticationStateProvider _auth;
		private string? _id;
		private bool _povezan;

		public PrijavaCircuitHandler(AktivnePrijave prijave, AuthenticationStateProvider auth)
		{
			_prijave = prijave;
			_auth = auth;
		}

		public override async Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
		{
			_id ??= (await _auth.GetAuthenticationStateAsync()).User.FindFirst(AktivnePrijave.ClaimTip)?.Value;
			if (_id is not null && !_povezan)
			{
				_povezan = true;
				_prijave.VezaUspostavljena(_id);
			}
		}

		public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
		{
			Prekini();
			return Task.CompletedTask;
		}

		public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
		{
			Prekini();
			return Task.CompletedTask;
		}

		private void Prekini()
		{
			if (!_povezan)
				return;
			_povezan = false;
			_prijave.VezaPrekinuta(_id!);
		}
	}
}
