package studio.desertcube.t1infra.fault;

import org.springframework.stereotype.Component;

import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicInteger;

/**
 * GUI-driven fault injection for the studio mock. Game timeout is 3s.
 */
@Component
public class FaultSettings {
    private final AtomicInteger delayMs = new AtomicInteger(0);
    private final AtomicInteger failNext = new AtomicInteger(0);
    private final AtomicBoolean steamOutage = new AtomicBoolean(false);
    private final AtomicBoolean forceTimeout = new AtomicBoolean(false);

    public int getDelayMs() {
        return delayMs.get();
    }

    public void setDelayMs(int ms) {
        delayMs.set(Math.max(0, Math.min(8000, ms)));
    }

    public int getFailNext() {
        return failNext.get();
    }

    public void setFailNext(int n) {
        failNext.set(Math.max(0, n));
    }

    public boolean consumeFailNext() {
        while (true) {
            int n = failNext.get();
            if (n <= 0) {
                return false;
            }
            if (failNext.compareAndSet(n, n - 1)) {
                return true;
            }
        }
    }

    public boolean isSteamOutage() {
        return steamOutage.get();
    }

    public void setSteamOutage(boolean on) {
        steamOutage.set(on);
    }

    public boolean isForceTimeout() {
        return forceTimeout.get();
    }

    public void setForceTimeout(boolean on) {
        forceTimeout.set(on);
    }
}
