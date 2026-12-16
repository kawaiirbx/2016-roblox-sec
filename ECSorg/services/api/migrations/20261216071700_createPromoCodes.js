/**
 * Create promotional codes and redemption records
 * @param {import('knex')} knex
 */
exports.up = async (knex) => {
    await knex.schema.createTable('promo_code', (t) => {
        t.bigIncrements('id').notNullable().unsigned();
        t.string('code', 32).notNullable().unique();
        t.string('reward_type', 16).notNullable();
        t.bigInteger('amount').nullable();
        t.bigInteger('asset_id').nullable();
        t.bigInteger('created_by').notNullable().unsigned();
        t.boolean('is_active').notNullable().defaultTo(true);
        t.timestamp('created_at').notNullable().defaultTo(knex.fn.now());
        t.index(['is_active']);
    });

    await knex.schema.createTable('promo_code_redemption', (t) => {
        t.bigIncrements('id').notNullable().unsigned();
        t.bigInteger('promo_code_id').notNullable().unsigned()
            .references('id').inTable('promo_code').onDelete('CASCADE');
        t.bigInteger('user_id').notNullable().unsigned()
            .references('id').inTable('user').onDelete('CASCADE');
        t.timestamp('redeemed_at').notNullable().defaultTo(knex.fn.now());
        t.unique(['promo_code_id', 'user_id']);
        t.index(['user_id']);
    });
};

/**
 * Drop promotional code tables
 * @param {import('knex')} knex
 */
exports.down = async (knex) => {
    await knex.schema.dropTable('promo_code_redemption');
    await knex.schema.dropTable('promo_code');
};
