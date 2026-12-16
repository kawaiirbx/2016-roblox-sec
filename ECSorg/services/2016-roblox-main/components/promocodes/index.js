import React, { useState } from "react";
import { createUseStyles } from "react-jss";
import { getFullUrl } from "../../lib/request";
import request from "../../lib/request";

const useStyles = createUseStyles({
  page: {
    maxWidth: '744px',
    margin: '18px auto 0',
    padding: '0 12px',
  },
  title: {
    margin: '0 0 15px',
    color: '#303030',
    fontSize: '29px',
    fontWeight: 600,
  },
  columns: {
    display: 'grid',
    gridTemplateColumns: 'minmax(0, 1fr) minmax(220px, 0.65fr)',
    columnGap: '40px',
    '@media(max-width: 700px)': {
      gridTemplateColumns: 'minmax(0, 1fr)',
      rowGap: '20px',
    },
  },
  instructions: {
    minHeight: '178px',
    paddingRight: '20px',
    borderRight: '1px solid #d8d8d8',
    '@media(max-width: 700px)': {
      minHeight: 0,
      padding: '0 0 18px',
      borderRight: 0,
      borderBottom: '1px solid #d8d8d8',
    },
  },
  subheading: {
    margin: 0,
    color: '#252525',
    fontSize: '14px',
    fontWeight: 600,
  },
  paragraph: {
    margin: '6px 0 0',
    fontSize: '14px',
    lineHeight: 1.4,
  },
  form: {
    paddingTop: '16px',
  },
  label: {
    display: 'block',
    marginBottom: '8px',
    fontSize: '14px',
    fontWeight: 600,
  },
  input: {
    width: '100%',
    minWidth: 0,
    height: '36px',
    marginBottom: '10px',
  },
  button: {
    border: '1px solid var(--roktane-accent)',
    borderRadius: '3px',
    background: 'var(--roktane-accent)',
    color: 'var(--roktane-accent-contrast)',
    padding: '6px 14px',
    '&:disabled': {
      opacity: 0.65,
    },
  },
  message: {
    marginTop: '12px',
    fontSize: '14px',
  },
});

const PromoCodes = () => {
  const s = useStyles();
  const [code, setCode] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [message, setMessage] = useState(null);
  const [isSuccess, setIsSuccess] = useState(false);

  const redeem = async (event) => {
    event.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setMessage(null);
    setIsSuccess(false);
    try {
      const response = await request('POST', getFullUrl('billing', '/v1/promocodes/redeem'), { code });
      setMessage(response.data.success ? response.data.successMsg : response.data.errorMsg);
      setIsSuccess(response.data.success === true);
      if (response.data.success) setCode('');
    } catch (error) {
      setMessage(error.message || 'Unable to redeem this code. Please try again.');
    } finally {
      setSubmitting(false);
    }
  };

  return <main className={s.page}>
    <h1 className={s.title}>Redeem Promocodes</h1>
    <div className={s.columns}>
      <section className={s.instructions} aria-labelledby='promo-how-to-use'>
        <h2 className={s.subheading} id='promo-how-to-use'>How to Use</h2>
        <p className={s.paragraph}>Enter a Roktane promotional code below to claim its reward.</p>
        <p className={s.paragraph}>Each promotional code can be redeemed once per account.</p>
      </section>
      <form className={s.form} onSubmit={redeem}>
        <label className={s.label} htmlFor='promotion-code'>Enter Your Code:</label>
        <input
          className={'form-control ' + s.input}
          id='promotion-code'
          name='code'
          type='text'
          autoComplete='off'
          maxLength={32}
          value={code}
          onChange={event => setCode(event.currentTarget.value)}
          required
        />
        <button className={s.button} type='submit' disabled={submitting || !code.trim()}>
          {submitting ? 'Redeeming…' : 'Redeem'}
        </button>
        {message && <p className={s.message + (isSuccess ? ' text-success' : ' text-danger')} role='status'>{message}</p>}
      </form>
    </div>
  </main>;
};

export default PromoCodes;
