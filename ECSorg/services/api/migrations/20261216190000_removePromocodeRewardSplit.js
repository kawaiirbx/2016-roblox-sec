exports.up = async (knex) => {
    await knex.schema.alterTable('promocode', (t) => {
        t.dropColumn('split_reward');
    });
};

exports.down = async (knex) => {
    await knex.schema.alterTable('promocode', (t) => {
        t.boolean('split_reward').notNullable().defaultTo(false);
    });
};
