<script lang="ts">
	import Main from "../components/templates/Main.svelte";
	import request from "../lib/request";
	import * as rank from "../stores/rank";

	type PromoCode = {
		id: number;
		code: string;
		rewardType: "robux" | "tickets" | "asset";
		amount: number | null;
		assetId: number | null;
		createdAt: string;
		redemptionCount: number;
	};

	let codes: PromoCode[] = [];
	let code = "";
	let generateRandom = true;
	let rewardType: "robux" | "tickets" | "asset" = "robux";
	let amount = 100;
	let assetId = "";
	let disabled = false;
	let errorMessage = "";
	let successMessage = "";
	let canManage = false;

	const loadCodes = async () => {
		const response = await request.get<PromoCode[]>("/promocodes");
		codes = response.data;
	};

	rank.promise.then(async () => {
		canManage = rank.hasPermission("ManagePromocodes");
		if (!canManage) return;
		try {
			await loadCodes();
		} catch (error) {
			errorMessage = error.message || "Could not load promotional codes.";
		}
	});

	const createCode = async (event: Event) => {
		event.preventDefault();
		if (disabled) return;

		disabled = true;
		errorMessage = "";
		successMessage = "";
		try {
			const response = await request.post<{ code: string }>("/promocodes", {
				code: generateRandom ? null : code,
				generateRandom,
				rewardType,
				amount: rewardType === "asset" ? 0 : Number(amount),
				assetId: rewardType === "asset" ? Number(assetId) : null,
			});
			successMessage = `Created promocode ${response.data.code}.`;
			code = "";
			assetId = "";
			await loadCodes();
		} catch (error) {
			errorMessage = error.message || "Could not create promotional code.";
		} finally {
			disabled = false;
		}
	};
</script>

<svelte:head>
	<title>Manage Promocodes</title>
</svelte:head>

<Main>
	<div class="row">
		<div class="col-12">
			<h1>Manage Promocodes</h1>
			<p>Create custom or random single-use codes for Robux, Tix, or an approved hat asset.</p>
			{#if errorMessage}<p class="text-danger" role="alert">{errorMessage}</p>{/if}
			{#if successMessage}<p class="text-success" role="status">{successMessage}</p>{/if}
		</div>
		{#if canManage}
			<div class="col-12 col-lg-6">
				<form class="card card-body" on:submit={createCode}>
					<div class="form-check mb-3">
						<input class="form-check-input" id="generate-random" type="checkbox" bind:checked={generateRandom} />
						<label class="form-check-label" for="generate-random">Generate a random code</label>
					</div>
					{#if !generateRandom}
						<label for="promo-code">Custom code</label>
						<input class="form-control mb-3" id="promo-code" bind:value={code} maxlength="32" required />
					{/if}

					<label for="reward-type">Reward</label>
					<select class="form-select mb-3" id="reward-type" bind:value={rewardType}>
						<option value="robux">Robux</option>
						<option value="tickets">Tix</option>
						<option value="asset">Hat by asset ID</option>
					</select>

					{#if rewardType === "asset"}
						<label for="promo-asset-id">Hat asset ID</label>
						<input class="form-control mb-3" id="promo-asset-id" type="number" min="1" bind:value={assetId} required />
					{:else}
						<label for="promo-amount">Amount</label>
						<input class="form-control mb-3" id="promo-amount" type="number" min="1" max="10000000" bind:value={amount} required />
					{/if}

					<button class="btn btn-primary align-self-start" type="submit" disabled={disabled}>
						{disabled ? "Creating..." : "Create Promocode"}
					</button>
				</form>
			</div>
			<div class="col-12 mt-4">
				<h2>Existing Promocodes</h2>
				<div class="table-responsive">
					<table class="table">
						<thead>
							<tr>
								<th>Code</th>
								<th>Reward</th>
								<th>Redemptions</th>
								<th>Created</th>
							</tr>
						</thead>
						<tbody>
							{#each codes as promo}
								<tr>
									<td>{promo.code}</td>
									<td>
										{#if promo.rewardType === "asset"}
											Hat asset #{promo.assetId}
										{:else}
											{promo.amount} {promo.rewardType === "robux" ? "Robux" : "Tix"}
										{/if}
									</td>
									<td>{promo.redemptionCount}</td>
									<td>{new Date(promo.createdAt).toLocaleString()}</td>
								</tr>
							{:else}
								<tr><td colspan="4">No promotional codes created yet.</td></tr>
							{/each}
						</tbody>
					</table>
				</div>
			</div>
		{:else}
			<div class="col-12"><p>You do not have permission to manage promotional codes.</p></div>
		{/if}
	</div>
</Main>
