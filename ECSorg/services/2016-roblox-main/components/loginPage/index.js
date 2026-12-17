// TODO: Add a password reset link once the page is available.

import React from "react";
import LoginArea from "./components/loginArea";
import SignUpArea from "./components/signUpArea";

const Login = () => {
    return <div className='container'>
        <div className='row'>
            <div className='col-12 col-lg-6 divider-right'>
                <LoginArea></LoginArea>
            </div>
            <div className='col-12 col-lg-6'>
                <SignUpArea></SignUpArea>
            </div>
        </div>
        <div className='mt-4 divider-bottom'></div>
    </div>
}

export default Login;