<script lang="ts">
	import { onMount } from "svelte";
	import Main from "../components/templates/Main.svelte";
	import request from "../lib/request";
	import * as rank from "../stores/rank";

	let promocodes: any[] = [];
	let redemptions: any[] = [];
	let selectedId: number | null = null;
	let codeMode = "random";
	let code = "";
	let rewardType = "Robux";
	let rewardAmount = "";
	let assetId = "";
	let maxRedemptions = "1";
	let loading = true;
	let saving = false;
	let errorMessage = "";
	let successMessage = "";

	const loadPromocodes = async () => {
		const result = await request.get("/promocodes");
		promocodes = result.data;
	};

	onMount(async () => {
		await rank.promise;
		if (!rank.hasPermission("ManagePromocodes")) {
			errorMessage = "You do not have permission to manage promocodes.";
			loading = false;
			return;
		}
		try {
			await loadPromocodes();
		} catch (error) {
			errorMessage = error.message;
		} finally {
			loading = false;
		}
	});

	const createPromocode = async (event: Event) => {
		event.preventDefault();
		errorMessage = "";
		successMessage = "";
		saving = true;
		try {
			const result = await request.post("/promocodes", {
				code: codeMode === "custom" ? code : null,
				rewardType,
				rewardAmount: rewardType === "Asset" ? null : Number(rewardAmount),
				assetId: rewardType === "Asset" ? Number(assetId) : null,
				maxRedemptions: Number(maxRedemptions),
			});
			successMessage = `Promocode created: ${result.data.code}`;
			code = "";
			rewardAmount = "";
			assetId = "";
			await loadPromocodes();
		} catch (error) {
			errorMessage = error.message;
		} finally {
			saving = false;
		}
	};

	const loadRedemptions = async (id: number) => {
		errorMessage = "";
		selectedId = id;
		try {
			const result = await request.get(`/promocodes/${id}/redemptions`);
			redemptions = result.data;
		} catch (error) {
			errorMessage = error.message;
		}
	};

	const deactivatePromocode = async (id: number) => {
		if (!window.confirm("Deactivate this promocode? It can no longer be redeemed.")) return;
		errorMessage = "";
		try {
			await request.delete(`/promocodes/${id}`);
			await loadPromocodes();
		} catch (error) {
			errorMessage = error.message;
		}
	};
</script>

<svelte:head>
	<title>Promocodes</title>
</svelte:head>

<Main>
	<div class="row">
		<div class="col-12">
			<h1>Promocodes</h1>
			{#if errorMessage}<p class="text-danger">{errorMessage}</p>{/if}
			{#if successMessage}<p class="text-success">{successMessage}</p>{/if}
		</div>

		<div class="col-12 col-lg-5">
			<h2>Create promocode</h2>
			<form on:submit={createPromocode}>
				<label for="code-mode">Code</label>
				<select id="code-mode" class="form-select mb-2" bind:value={codeMode}>
					<option value="random">Generate a random code</option>
					<option value="custom">Choose a custom code</option>
				</select>
				{#if codeMode === "custom"}
					<input class="form-control mb-2" bind:value={code} maxlength="32" minlength="3" pattern="[A-Za-z0-9_-]+" placeholder="Custom code" required />
				{/if}

				<label for="reward-type">Reward</label>
				<select id="reward-type" class="form-select mb-2" bind:value={rewardType}>
					<option value="Robux">Robux</option>
					<option value="Tickets">Tix</option>
					<option value="Asset">Hat by asset ID</option>
				</select>
				{#if rewardType === "Asset"}
					<label for="asset-id">Hat asset ID</label>
					<input id="asset-id" class="form-control mb-2" type="number" min="1" bind:value={assetId} required />
				{:else}
					<label for="reward-amount">Amount (1–10,000,000)</label>
					<input id="reward-amount" class="form-control mb-2" type="number" min="1" max="10000000" bind:value={rewardAmount} required />
				{/if}

				<label for="max-redemptions">Maximum redemptions</label>
				<input id="max-redemptions" class="form-control mb-3" type="number" min="1" max="1000000" bind:value={maxRedemptions} required />
				<button class="btn btn-primary" disabled={saving}>{saving ? "Creating..." : "Create promocode"}</button>
			</form>
		</div>

		<div class="col-12 mt-4">
			<h2>Existing promocodes</h2>
			{#if loading}
				<p>Loading promocodes...</p>
			{:else}
				<div class="table-responsive">
					<table class="table">
						<thead>
							<tr>
								<th>Code</th><th>Reward</th><th>Redemptions</th><th>Status</th><th>Created</th><th>Actions</th>
							</tr>
						</thead>
						<tbody>
							{#each promocodes as promo}
								<tr>
									<td>{promo.code}</td>
									<td>{promo.rewardType === "Asset" ? `Hat ${promo.assetId}` : `${promo.rewardAmount} ${promo.rewardType}`}</td>
									<td>{promo.redemptionCount} / {promo.maxRedemptions}</td>
									<td>{promo.isActive ? "Active" : "Inactive"}</td>
									<td>{new Date(promo.createdAt).toLocaleString()}</td>
									<td>
										<button class="btn btn-sm btn-outline-primary" on:click={() => loadRedemptions(promo.id)}>History</button>
										{#if promo.isActive}
											<button class="btn btn-sm btn-outline-danger ms-1" on:click={() => deactivatePromocode(promo.id)}>Deactivate</button>
										{/if}
									</td>
								</tr>
							{:else}
								<tr><td colspan="6">No promocodes created.</td></tr>
							{/each}
						</tbody>
					</table>
				</div>
			{/if}
		</div>

		{#if selectedId !== null}
			<div class="col-12 mt-3">
				<h2>Redemption history</h2>
				<table class="table">
					<thead><tr><th>User ID</th><th>Username</th><th>Redeemed at</th></tr></thead>
					<tbody>
						{#each redemptions as entry}
							<tr><td>{entry.userId}</td><td>{entry.username}</td><td>{new Date(entry.redeemedAt).toLocaleString()}</td></tr>
						{:else}
							<tr><td colspan="3">No redemptions yet.</td></tr>
						{/each}
					</tbody>
				</table>
			</div>
		{/if}
	</div>
</Main>
