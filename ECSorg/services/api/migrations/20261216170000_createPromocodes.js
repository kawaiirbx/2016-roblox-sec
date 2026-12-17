exports.up = async (knex) => {
    await knex.schema.createTable('promocode', (t) => {
        t.bigIncrements('id').notNullable().unsigned();
        t.string('code', 32).notNullable().unique();
        t.string('reward_type', 16).notNullable();
        t.bigInteger('reward_amount').nullable().unsigned();
        t.bigInteger('asset_id').nullable().unsigned();
        t.integer('max_redemptions').notNullable().unsigned();
        t.bigInteger('created_by').notNullable().unsigned();
        t.boolean('is_active').notNullable().defaultTo(true);
        t.dateTime('created_at').notNullable().defaultTo(knex.fn.now());
    });

    await knex.schema.createTable('promocode_redemption', (t) => {
        t.bigIncrements('id').notNullable().unsigned();
        t.bigInteger('promocode_id').notNullable().unsigned();
        t.bigInteger('user_id').notNullable().unsigned();
        t.dateTime('redeemed_at').notNullable().defaultTo(knex.fn.now());
        t.unique(['promocode_id', 'user_id']);
        t.index(['promocode_id', 'redeemed_at']);
    });
};

exports.down = async (knex) => {
    await knex.schema.dropTable('promocode_redemption');
    await knex.schema.dropTable('promocode');
};
