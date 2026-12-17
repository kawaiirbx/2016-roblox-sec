exports.up = async (knex) => {
    await knex.schema.alterTable('promocode', (t) => {
        t.string('reward_type_2', 16).nullable();
        t.bigInteger('reward_amount_2').nullable().unsigned();
        t.bigInteger('asset_id_2').nullable().unsigned();
    });
};

exports.down = async (knex) => {
    await knex.schema.alterTable('promocode', (t) => {
        t.dropColumn('asset_id_2');
        t.dropColumn('reward_amount_2');
        t.dropColumn('reward_type_2');
    });
};
