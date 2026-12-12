import { zodResolver } from "@hookform/resolvers/zod";
import { ArrowLeft, ArrowUpRight, Eye, EyeOff, KeyRound, LockKeyhole, Mail, ShieldCheck } from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";
import { z } from "zod";
import { Button } from "../../components/ui/button";
import { isDemoMode, login } from "../../lib/api";
import { demoUser, useAuthStore } from "../../store/auth-store";

const loginSchema = z.object({
  email: z.string().email("Enter a valid work email."),
  password: z.string().min(8, "Password must be at least 8 characters."),
});

type LoginValues = z.infer<typeof loginSchema>;

export default function AuthPages({ page }: { page: "login" | "forgot" }) {
  return page === "login" ? <LoginPage /> : <ForgotPasswordPage />;
}

function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const user = useAuthStore((state) => state.user);
  const setSession = useAuthStore((state) => state.setSession);
  const [visible, setVisible] = useState(false);
  const [serverError, setServerError] = useState("");
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: "", password: "" },
  });

  if (user) return <Navigate to="/" replace />;

  const onSubmit = async (values: LoginValues) => {
    setServerError("");
    try {
      if (isDemoMode) {
        setSession(demoUser, "demo-session");
      } else {
        const session = await login(values.email, values.password);
        setSession(session.user, session.accessToken);
      }
      const redirectTo = (location.state as { from?: string } | null)?.from ?? "/";
      navigate(redirectTo, { replace: true });
    } catch (error) {
      setServerError("We couldn't sign you in. Check your credentials and try again.");
    }
  };

  return (
    <main className="login-shell">
      <div className="login-noise" aria-hidden="true" />
      <section className="login-story" aria-label="StackVeil product">
        <Link className="brand-lockup" to="/login" aria-label="StackVeil home">
          <BrandMark />
          <span>stackveil</span>
        </Link>
        <div className="login-story-copy">
          <p className="eyebrow"><span className="eyebrow-dot" /> THE OPERATIONS LAYER</p>
          <h1>Clear work.<br /><span>Quiet momentum.</span></h1>
          <p className="login-intro">
            One considered workspace for the projects, people, and decisions that move your business forward.
          </p>
          <div className="login-proof">
            <div className="proof-icon"><ShieldCheck size={17} /></div>
            <div>
              <strong>Built for trust</strong>
              <span>Secure by design. Calm by default.</span>
            </div>
            <ArrowUpRight size={16} className="proof-arrow" />
          </div>
        </div>
        <div className="login-orbit orbit-one" aria-hidden="true" />
        <div className="login-orbit orbit-two" aria-hidden="true" />
        <div className="login-footnote">STACKVEIL / WORKSPACE ACCESS</div>
      </section>

      <section className="login-panel">
        <div className="login-panel-inner">
          <div className="mobile-brand"><BrandMark /><span>stackveil</span></div>
          <div className="login-heading">
            <p className="eyebrow">WELCOME BACK</p>
            <h2>Sign in to your workspace</h2>
            <p>Use your StackVeil account to continue.</p>
          </div>

          {isDemoMode && (
            <div className="preview-notice">
              <span className="preview-indicator" />
              Preview mode is on. Use any work email and password.
            </div>
          )}

          <form className="auth-form" onSubmit={handleSubmit(onSubmit)} noValidate>
            <label className="field-label" htmlFor="email">Work email</label>
            <div className={`auth-input-wrap ${errors.email ? "has-error" : ""}`}>
              <Mail size={17} aria-hidden="true" />
              <input
                autoComplete="email"
                id="email"
                placeholder="you@company.com"
                type="email"
                {...register("email")}
              />
            </div>
            {errors.email && <span className="field-error">{errors.email.message}</span>}

            <div className="password-label-row">
              <label className="field-label" htmlFor="password">Password</label>
              <Link to="/forgot-password" className="quiet-link">Forgot password?</Link>
            </div>
            <div className={`auth-input-wrap ${errors.password ? "has-error" : ""}`}>
              <LockKeyhole size={17} aria-hidden="true" />
              <input
                autoComplete="current-password"
                id="password"
                placeholder="Enter your password"
                type={visible ? "text" : "password"}
                {...register("password")}
              />
              <button
                className="password-toggle"
                type="button"
                aria-label={visible ? "Hide password" : "Show password"}
                onClick={() => setVisible((value) => !value)}
              >
                {visible ? <EyeOff size={16} /> : <Eye size={16} />}
              </button>
            </div>
            {errors.password && <span className="field-error">{errors.password.message}</span>}

            {serverError && <p className="form-error" role="alert">{serverError}</p>}

            <Button className="sign-in-button" type="submit" size="lg" disabled={isSubmitting}>
              {isSubmitting ? "Signing in..." : "Continue to workspace"}
              <ArrowUpRight size={16} />
            </Button>
          </form>

          <div className="login-divider"><span /> <small>SECURE ACCESS</small> <span /></div>
          <div className="secure-caption"><KeyRound size={14} /> Your session is encrypted and protected.</div>
          <p className="login-legal">By continuing, you agree to your organization’s access and security policies.</p>
        </div>
        <div className="login-footer"><span>© 2026 StackVeil</span><span>STATUS <i /> ALL SYSTEMS OPERATIONAL</span></div>
      </section>
    </main>
  );
}

function ForgotPasswordPage() {
  return (
    <main className="forgot-shell">
      <Link to="/login" className="brand-lockup"><BrandMark /><span>stackveil</span></Link>
      <section className="forgot-card">
        <div className="forgot-icon"><KeyRound size={20} /></div>
        <p className="eyebrow">ACCOUNT RECOVERY</p>
        <h1>Password recovery</h1>
        <p className="forgot-copy">
          Password recovery email is not configured for this workspace yet. Contact your administrator to reset your access.
        </p>
        <Button asChild variant="secondary" className="w-full">
          <Link to="/login"><ArrowLeft size={15} /> Return to sign in</Link>
        </Button>
      </section>
      <p className="forgot-footnote">STACKVEIL / PROTECTED WORKSPACE</p>
    </main>
  );
}

export function BrandMark({ className = "" }: { className?: string }) {
  return (
    <span className={`brand-mark ${className}`} aria-hidden="true">
      <svg viewBox="0 0 34 34" fill="none">
        <path d="M25.2 5.2H13.7a7.1 7.1 0 0 0-5.3 2.4L5.1 11.4a2.1 2.1 0 0 0 1.6 3.5h11.4a7.1 7.1 0 0 1 5.3 2.4l3.3 3.8a2.1 2.1 0 0 1-1.6 3.5H13.7a7.1 7.1 0 0 0-5.3 2.4" stroke="currentColor" strokeWidth="4.3" strokeLinecap="round" />
        <path d="m8.6 7.6 3.2 3.7m10.9 11.1 3.1 3.7" stroke="currentColor" strokeWidth="4.3" strokeLinecap="round" />
      </svg>
    </span>
  );
}
