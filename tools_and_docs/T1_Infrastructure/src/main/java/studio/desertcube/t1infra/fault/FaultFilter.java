package studio.desertcube.t1infra.fault;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.springframework.core.Ordered;
import org.springframework.core.annotation.Order;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;
import studio.desertcube.t1infra.log.RequestLog;

import java.io.IOException;

@Component
@Order(Ordered.HIGHEST_PRECEDENCE)
public class FaultFilter extends OncePerRequestFilter {
    private final FaultSettings faults;
    private final RequestLog log;

    public FaultFilter(FaultSettings faults, RequestLog log) {
        this.faults = faults;
        this.log = log;
    }

    @Override
    protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response, FilterChain chain)
            throws ServletException, IOException {
        long start = System.currentTimeMillis();
        String path = request.getRequestURI();
        if (path.startsWith("/v1/")) {
            if (faults.isForceTimeout()) {
                sleep(4500);
            } else if (faults.getDelayMs() > 0) {
                sleep(faults.getDelayMs());
            }
            if (faults.consumeFailNext()) {
                response.setStatus(503);
                response.setContentType("application/json");
                response.getWriter().write("{\"ok\":false,\"error\":\"injected_failure\"}");
                log.http(request.getMethod(), path, 503, System.currentTimeMillis() - start, "injected 503");
                return;
            }
            if (faults.isSteamOutage() && path.startsWith("/v1/steam")) {
                response.setStatus(503);
                response.setContentType("application/json");
                response.getWriter().write("{\"ok\":false,\"error\":\"steam_outage\"}");
                log.http(request.getMethod(), path, 503, System.currentTimeMillis() - start, "steam outage");
                return;
            }
        }
        chain.doFilter(request, response);
        log.http(request.getMethod(), path, response.getStatus(), System.currentTimeMillis() - start, "");
    }

    private static void sleep(int ms) {
        try {
            Thread.sleep(ms);
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
        }
    }
}
