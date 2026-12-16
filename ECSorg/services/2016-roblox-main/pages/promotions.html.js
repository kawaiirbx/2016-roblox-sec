import React, { useState } from "react";
import { createUseStyles } from "react-jss";
import AuthenticationStore from "../stores/authentication";
import request, { getFullUrl } from "../lib/request";

const useStyles = createUseStyles({
  page: {
    width: 'min(calc(100% - 32px), 744px)',
    margin: '18px auto 0',
    color: '#393b3d',
  },
  title: {
    margin: '0 0 15px 12px',
    color: '#303030',
    fontSize: '29px',
    fontWeight: 600,
    lineHeight: 1.2,
  },
  columns: {
    display: 'grid',
    gridTemplateColumns: '438px minmax(0, 1fr)',
    columnGap: '66px',
    alignItems: 'start',
    '@media(max-width: 760px)': {
      gridTemplateColumns: 'minmax(0, 1fr)',
      rowGap: '20px',
    },
  },
  instructions: {
    minHeight: '178px',
    paddingRight: '17px',
    borderRight: '1px solid #d8d8d8',
    '& h2': {
      margin: 0,
      color: '#252525',
      fontSize: '14px',
      fontWeight: 600,
      lineHeight: 1.3,
    },
    '& p': {
      margin: '6px 0 0',
      fontSize: '14px',
      lineHeight: 1.4,
      '& + p': {
        marginTop: '16px',
      },
    },
    '@media(max-width: 760px)': {
      minHeight: 0,
      padding: '0 0 18px',
      borderRight: 0,
      borderBottom: '1px solid #d8d8d8',
    },
  },
  expiryNote: {
    marginTop: '34px!important',
    color: '#888',
    '@media(max-width: 760px)': {
      marginTop: '16px!important',
    },
  },
  codeEntry: {
    paddingTop: '16px',
    '@media(max-width: 760px)': {
      paddingTop: 0,
    },
  },
  label: {
    display: 'block',
    margin: '0 0 14px',
    color: '#252525',
    fontSize: '14px',
    fontWeight: 600,
    lineHeight: 1.3,
  },
  form: {
    display: 'flex',
    alignItems: 'stretch',
    gap: '3px',
  },
  input: {
    width: '147px',
    height: '29px',
    padding: '3px 6px',
    border: '1px solid #ccc',
    borderRadius: 0,
    background: '#fff',
    color: '#333',
    font: 'inherit',
    fontSize: '14px',
  },
  feedback: {
    marginTop: '12px',
  },
  button: {
    height: '29px',
    padding: '3px 9px',
    border: '1px solid #5cb85c',
    borderRadius: 0,
    background: '#76b87a',
    color: '#fff',
    font: 'inherit',
    fontSize: '14px',
    lineHeight: 1.2,
  },
});

export default function PromotionsPage() {
  const styles = useStyles();
  const auth = AuthenticationStore.useContainer();
  const [code, setCode] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const redeem = async (event) => {
    event.preventDefault();
    setMessage("");
    setError("");
    setSubmitting(true);
    try {
      const result = await request(
        "POST",
        getFullUrl("promotions", "/v1/redeem"),
        { code },
      );
      setMessage(`Promocode redeemed! You received ${result.data.reward}.`);
      setCode("");
    } catch (requestError) {
      setError(requestError.message || "Unable to redeem this promocode.");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className={styles.page}>
      <h1 className={styles.title}>Redeem Kawaii Promotions</h1>
      <div className={styles.columns}>
        <section className={styles.instructions} aria-labelledby="how-to-use">
          <h2 id="how-to-use">How to Use</h2>
          <p>Have you received a Kawaii promotional code from one of our events or giveaways?</p>
          <p>This is the place to claim your reward. Enter your promotional code in the section to the right.</p>
          <p className={styles.expiryNote}>Promotional codes may expire, or only be active for a short time.</p>
        </section>
        <section className={styles.codeEntry} aria-labelledby="enter-code">
          <label className={styles.label} id="enter-code" htmlFor="promocode">Enter Your Code:</label>
          {!auth.isPending && !auth.isAuthenticated && (
            <p>Please log in to redeem a promocode.</p>
          )}
          {auth.isAuthenticated && (
            <form className={styles.form} onSubmit={redeem}>
              <input
                id="promocode"
                className={styles.input}
                value={code}
                onChange={(event) => setCode(event.target.value)}
                maxLength={32}
                autoComplete="off"
                required
              />
              <button className={styles.button} disabled={submitting}>
                {submitting ? "Redeeming..." : "Redeem"}
              </button>
            </form>
          )}
          {message && <p className={`text-success ${styles.feedback}`}>{message}</p>}
          {error && <p className={`text-danger ${styles.feedback}`}>{error}</p>}
        </section>
      </div>
    </main>
  );
}
