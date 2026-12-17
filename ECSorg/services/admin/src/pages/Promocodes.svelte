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
	let rewardType2 = "";
	let rewardAmount2 = "";
	let assetId2 = "";
	let maxRedemptions = "1";
	let loading = true;
	let saving = false;
	let errorMessage = "";
	let successMessage = "";

	$: if (rewardType2 && rewardType2 === rewardType) {
		rewardType2 = "";
		rewardAmount2 = "";
		assetId2 = "";
	}

	const formatReward = (type: string, amount: number | null, hatId: number | null) =>
		type === "Asset" ? `Hat ${hatId}` : `${amount} ${type === "Tickets" ? "Tix" : type}`;

	const formatRewards = (promo: any) => [
		formatReward(promo.rewardType, promo.rewardAmount, promo.assetId),
		promo.rewardType2 && formatReward(promo.rewardType2, promo.rewardAmount2, promo.assetId2),
	].filter(Boolean).join(" + ");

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
				rewardType2: rewardType2 || null,
				rewardAmount2: !rewardType2 || rewardType2 === "Asset" ? null : Number(rewardAmount2),
				assetId2: rewardType2 === "Asset" ? Number(assetId2) : null,
				maxRedemptions: Number(maxRedemptions),
			});
			successMessage = `Promocode created: ${result.data.code}`;
			code = "";
			rewardAmount = "";
			assetId = "";
			rewardType2 = "";
			rewardAmount2 = "";
			assetId2 = "";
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
					<label for="reward-amount">Amount per redemption (1–10,000,000)</label>
					<input id="reward-amount" class="form-control mb-2" type="number" min="1" max="10000000" bind:value={rewardAmount} required />
				{/if}

				<label for="reward-type-2">Bonus reward (optional)</label>
				<select id="reward-type-2" class="form-select mb-2" bind:value={rewardType2}>
					<option value="">No bonus reward</option>
					<option value="Robux" disabled={rewardType === "Robux"}>Robux</option>
					<option value="Tickets" disabled={rewardType === "Tickets"}>Tix</option>
					<option value="Asset" disabled={rewardType === "Asset"}>Hat by asset ID</option>
				</select>
				{#if rewardType2 === "Asset"}
					<label for="asset-id-2">Bonus hat asset ID</label>
					<input id="asset-id-2" class="form-control mb-2" type="number" min="1" bind:value={assetId2} required />
				{:else if rewardType2}
					<label for="reward-amount-2">Bonus amount per redemption (1–10,000,000)</label>
					<input id="reward-amount-2" class="form-control mb-2" type="number" min="1" max="10000000" bind:value={rewardAmount2} required />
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
								<th>Code</th><th>Rewards</th><th>Redemptions</th><th>Status</th><th>Created</th><th>Actions</th>
							</tr>
						</thead>
						<tbody>
							{#each promocodes as promo}
								<tr>
									<td>{promo.code}</td>
									<td>{formatRewards(promo)} per redemption</td>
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
