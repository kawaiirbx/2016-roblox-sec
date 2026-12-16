import React from "react";
import { createUseStyles } from "react-jss";

const products = [
  { amount: '400', price: '$4.95', bonus: '50' },
  { amount: '800', price: '$9.95', bonus: '200' },
  { amount: '2,000', price: '$24.95', bonus: '750' },
  { amount: '4,500', price: '$49.95', bonus: '1,500' },
  { amount: '10,000', price: '$99.95', bonus: '5,000' },
  { amount: '22,500', price: '$199.95', bonus: '12,500' },
];

const useStyles = createUseStyles({
  page: {
    width: 'min(100% - 24px, 970px)',
    margin: '0 auto',
    padding: '18px 0 32px',
  },
  title: {
    margin: '0 0 18px',
    fontSize: '28px',
    fontWeight: 400,
  },
  section: {
    display: 'grid',
    gridTemplateColumns: 'repeat(2, minmax(0, 1fr))',
    gap: '16px',
    '@media(max-width: 640px)': {
      gridTemplateColumns: 'minmax(0, 1fr)',
    },
  },
  card: {
    minHeight: '95px',
    padding: '14px 16px',
    background: '#fff',
    boxShadow: '0 0 5px #bdbdbd',
  },
  purchase: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: '12px',
  },
  amount: {
    color: 'var(--roktane-accent)',
    fontSize: '30px',
    fontWeight: 300,
    whiteSpace: 'nowrap',
  },
  buyButton: {
    padding: '8px 14px',
    border: 0,
    borderRadius: '3px',
    background: 'var(--roktane-accent)',
    color: '#fff',
    fontSize: '15px',
    whiteSpace: 'nowrap',
  },
  bonus: {
    margin: '6px 0 0',
    color: '#888',
    fontSize: '12px',
    textAlign: 'right',
  },
  note: {
    marginTop: '18px',
    color: '#666',
    fontSize: '13px',
  },
});

const RobuxPage = () => {
  const s = useStyles();
  return <main className={s.page}>
    <h1 className={s.title}>Buy ROBUX™</h1>
    <section className={s.section} aria-label='Robux packages'>
      {products.map(product => <article className={s.card} key={product.amount}>
        <div className={s.purchase}>
          <span className={s.amount}>{product.amount} R$</span>
          <button type='button' className={s.buyButton} disabled>Buy for {product.price}</button>
        </div>
        <p className={s.bonus}>Builders Club members receive {product.bonus} bonus Robux.</p>
      </article>)}
    </section>
    <p className={s.note}>Robux purchases are not available yet.</p>
  </main>;
};

export const getServerSideProps = async () => ({
  props: {
    title: 'Buy Robux - Roktane',
  },
});

export default RobuxPage;
